using System.Collections;
using UnityEngine;
using FMODUnity;
using FMOD.Studio;

public class CarSoundEngine : MonoBehaviour
{
    [Header("Acceleration Events (0 = acc1 [F->1] ... 4 = acc5 [4->5])")]
    [SerializeField] private EventReference[] accelerationEvents;

    [Header("Steady Loop Events (0 = steady at 1 ... 4 = steady at 5)")]
    [SerializeField] private EventReference[] steadyEvents;

    [Header("Deceleration Events (0 = dec 1 to 0 [1->F], 1 = dec 2 to 1, 2 = dec 3 to 2, 3 = dec 4 to 3, 4 = dec 5 to 4)")]
    [SerializeField] private EventReference[] decelerationEvents;

    [Header("Upshift Events (0 = F->1 / 1->2, 1 = 2->3, 2 = 3->4, 3 = 4->5)")]
    [SerializeField] private EventReference[] upshiftEvents;

    [Header("Downshift Events (0 = down 1 to 0 [1->F], 1 = down 2 to 1, 2 = down 3 to 2, 3 = down 4 to 3, 4 = down 5 to 4)")]
    [SerializeField] private EventReference[] downshiftEvents;

    [Header("Steering Audio (A = Left, D = Right)")]
    [Tooltip("Assign steer left event (or assign the same steer event to both Left and Right)")]
    [SerializeField] private EventReference steerLeftEvent;

    [Tooltip("Assign steer right event (if left empty, Steer Left Event will be used for both directions)")]
    [SerializeField] private EventReference steerRightEvent;

    [Header("Crash Audio")]
    [SerializeField] private EventReference crashSoundEvent;
    [SerializeField] private bool crashOnCollision = true;
    [SerializeField] private float minCrashSpeedKmh = 2.0f;

    [Header("Bank Name")]
    [SerializeField] private string engineBankName = "updated sound of the engine";

    [Header("Settings")]
    [SerializeField] private float transitionDuration = 4.0f;
    [SerializeField] private float tapThreshold = 0.25f;
    [SerializeField] private Rigidbody carRigidbody;

    private int currentGear = 0; // 0 = 'F' (0 km/h static / silent)
    public int CurrentGear => currentGear;
    public string CurrentGearLabel => currentGear == 0 ? "F" : currentGear.ToString();

    private bool isCrashed = false;
    private bool isHoldingDownshift = false;
    private int gearBeforeDownshift = 0;
    private float downshiftHoldStartTime = 0f;
    private bool hasMovedThisRun = false;

    // Speed tracking for advancing check
    private float currentSpeedKmh = 0f;
    private bool hasExternalSpeedFeed = false;

    // Track active steering direction: -1 = Left (A), 0 = None, 1 = Right (D)
    private int currentSteerDirection = 0;

    private EventInstance activeEngineInstance;
    private EventInstance activeShiftOneShot;
    private EventInstance activeSteerInstance;
    private Coroutine stateCoroutine;

    void Start()
    {
        if (carRigidbody == null)
            carRigidbody = GetComponentInParent<Rigidbody>();

        isCrashed = false;
        isHoldingDownshift = false;
        currentGear = 0;
        gearBeforeDownshift = 0;
        hasMovedThisRun = false;
        currentSpeedKmh = 0f;
        currentSteerDirection = 0;

        StartCoroutine(WaitForFMODReady());
    }

    private IEnumerator WaitForFMODReady()
    {
        while (!RuntimeManager.IsInitialized)
        {
            yield return null;
        }

        if (!string.IsNullOrEmpty(engineBankName) && !RuntimeManager.HasBankLoaded(engineBankName))
        {
            RuntimeManager.LoadBank(engineBankName, true);
        }

        while (RuntimeManager.AnySampleDataLoading())
        {
            yield return null;
        }

        GameAudioSettings.Apply();
    }

    void OnDestroy()
    {
        if (stateCoroutine != null)
        {
            StopCoroutine(stateCoroutine);
            stateCoroutine = null;
        }
        StopOwnInstances(FMOD.Studio.STOP_MODE.IMMEDIATE);
    }

    void Update()
    {
        if (PauseMenuController.BlockDrivingInput || Time.timeScale == 0f || SceneFader.Instance.IsTransitioning || isCrashed) return;

        if (carRigidbody != null)
        {
            float speedKmh = carRigidbody.linearVelocity.magnitude * 3.6f;
            SetCurrentSpeed(speedKmh);
        }

        // Steering Input (A = Left, D = Right): plays ONLY while held AND car is advancing
        HandleSteeringAudio();

        if (Input.GetKeyDown(KeyCode.LeftShift) && !isHoldingDownshift)
        {
            ShiftUp();
        }

        if (BrakeHeld && (Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.Space)))
        {
            StartHoldDownshift();
        }

        if (!BrakeHeld && isHoldingDownshift)
        {
            float heldTime = Time.time - downshiftHoldStartTime;
            if (heldTime > tapThreshold && gearBeforeDownshift > 1)
            {
                CancelDownshiftAndGlideBackUp();
            }
        }
    }

    private static bool BrakeHeld =>
        Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow) || Input.GetKey(KeyCode.Space);

    private bool IsCarAdvancing()
    {
        // Must be in an active forward gear (1-5)
        if (currentGear <= 0) return false;

        // If a Rigidbody or SetCurrentSpeed is tracking speed, require actual forward speed > 0.1 km/h
        if (carRigidbody != null || hasExternalSpeedFeed)
        {
            return currentSpeedKmh > 0.1f;
        }

        // Fallback if using click-based gears without a Rigidbody/speed feed
        return true;
    }

    private void HandleSteeringAudio()
    {
        // If car is not advancing (static at 'F' or 0 km/h), immediately silence any steering sound
        if (!IsCarAdvancing())
        {
            if (currentSteerDirection != 0 || activeSteerInstance.isValid())
            {
                StopSteeringSoundImmediate();
            }
            return;
        }

        bool pressingLeft = Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow);
        bool pressingRight = Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow);

        int desiredDirection = 0;
        if (pressingLeft && !pressingRight) desiredDirection = -1;
        else if (pressingRight && !pressingLeft) desiredDirection = 1;

        if (desiredDirection != currentSteerDirection)
        {
            currentSteerDirection = desiredDirection;

            if (desiredDirection == 0)
            {
                // Key released -> cut steering sound immediately with zero tail
                StopSteeringSoundImmediate();
            }
            else if (desiredDirection == -1)
            {
                StartSteeringSound(steerLeftEvent);
            }
            else if (desiredDirection == 1)
            {
                EventReference rightRef = steerRightEvent.IsNull ? steerLeftEvent : steerRightEvent;
                StartSteeringSound(rightRef);
            }
        }
    }

    private void StartSteeringSound(EventReference steerRef)
    {
        StopSteeringSoundImmediate();

        if (steerRef.IsNull) return;

        activeSteerInstance = RuntimeManager.CreateInstance(steerRef);
        if (gameObject != null)
            RuntimeManager.AttachInstanceToGameObject(activeSteerInstance, gameObject);

        GameAudioSettings.Track(activeSteerInstance, GameSettings.Volume.Effects);
        activeSteerInstance.start();
    }

    private void StopSteeringSoundImmediate()
    {
        currentSteerDirection = 0;
        if (activeSteerInstance.isValid())
        {
            activeSteerInstance.stop(FMOD.Studio.STOP_MODE.IMMEDIATE);
            activeSteerInstance.release();
            activeSteerInstance.clearHandle();
        }
    }

    public void SetCurrentSpeed(float speedKmh)
    {
        hasExternalSpeedFeed = true;
        currentSpeedKmh = speedKmh;

        if (speedKmh > 0.5f)
            hasMovedThisRun = true;

        if (speedKmh <= 0.05f && hasMovedThisRun && !Input.GetKey(KeyCode.W) && !Input.GetKey(KeyCode.UpArrow))
        {
            ForceStaticSilence();
        }
    }

    private void ForceStaticSilence()
    {
        hasMovedThisRun = false;
        isHoldingDownshift = false;
        currentGear = 0;
        gearBeforeDownshift = 0;
        currentSpeedKmh = 0f;

        if (stateCoroutine != null)
        {
            StopCoroutine(stateCoroutine);
            stateCoroutine = null;
        }

        StopOwnInstances(FMOD.Studio.STOP_MODE.IMMEDIATE);
    }

    public void ShiftUp()
    {
        if (isCrashed || currentGear >= 5) return;

        int previousGear = currentGear;
        currentGear++;

        int upIndex = GetUpshiftIndexForBracket(previousGear);
        PlayShiftOneShot(upshiftEvents, upIndex);

        EventReference accRef = GetSafeEvent(accelerationEvents, currentGear - 1);
        StartSingleTransitionToSteady(accRef, currentGear);
    }

    private void StartHoldDownshift()
    {
        if (isCrashed || currentGear <= 0 || isHoldingDownshift) return;

        isHoldingDownshift = true;
        downshiftHoldStartTime = Time.time;

        if (stateCoroutine != null)
            StopCoroutine(stateCoroutine);

        stateCoroutine = StartCoroutine(HoldDownshiftRoutine());
    }

    private IEnumerator HoldDownshiftRoutine()
    {
        while (isHoldingDownshift && !isCrashed && currentGear > 0)
        {
            gearBeforeDownshift = currentGear;
            int targetLowerGear = currentGear - 1;
            int bracketIndex = gearBeforeDownshift - 1;

            PlayShiftOneShot(downshiftEvents, bracketIndex);

            EventReference decRef = GetSafeEvent(decelerationEvents, bracketIndex);
            StartEngineEvent(decRef);

            float elapsed = 0f;
            while (elapsed < transitionDuration)
            {
                if (isCrashed || !isHoldingDownshift) yield break;

                if (activeEngineInstance.isValid())
                {
                    activeEngineInstance.getPlaybackState(out PLAYBACK_STATE state);
                    if (state == PLAYBACK_STATE.STOPPED)
                        break;
                }

                elapsed += Time.deltaTime;
                yield return null;
            }

            currentGear = targetLowerGear;

            if (currentGear == 0)
            {
                ForceStaticSilence();
                yield break;
            }

            if (!BrakeHeld)
            {
                isHoldingDownshift = false;
                EventReference steadyRef = GetSafeEvent(steadyEvents, currentGear - 1);
                StartEngineEvent(steadyRef);
                stateCoroutine = null;
                yield break;
            }
        }

        isHoldingDownshift = false;
        stateCoroutine = null;
    }

    private void CancelDownshiftAndGlideBackUp()
    {
        isHoldingDownshift = false;

        if (stateCoroutine != null)
        {
            StopCoroutine(stateCoroutine);
            stateCoroutine = null;
        }

        int lowerGear = Mathf.Clamp(gearBeforeDownshift - 1, 0, 4);
        currentGear = Mathf.Clamp(gearBeforeDownshift, 1, 5);

        int upIndex = GetUpshiftIndexForBracket(lowerGear);
        PlayShiftOneShot(upshiftEvents, upIndex);

        EventReference accRef = GetSafeEvent(accelerationEvents, currentGear - 1);
        StartSingleTransitionToSteady(accRef, currentGear);
    }

    private int GetUpshiftIndexForBracket(int fromGear)
    {
        if (upshiftEvents == null || upshiftEvents.Length == 0) return 0;
        if (upshiftEvents.Length >= 5)
            return Mathf.Clamp(fromGear, 0, upshiftEvents.Length - 1);
        return (fromGear == 0) ? 0 : Mathf.Clamp(fromGear - 1, 0, upshiftEvents.Length - 1);
    }

    private void StartSingleTransitionToSteady(EventReference transitionEvent, int targetGear)
    {
        if (stateCoroutine != null)
            StopCoroutine(stateCoroutine);

        StartEngineEvent(transitionEvent);
        stateCoroutine = StartCoroutine(WaitAndSwitchToSteady(targetGear));
    }

    private IEnumerator WaitAndSwitchToSteady(int targetGear)
    {
        float elapsed = 0f;
        while (elapsed < transitionDuration)
        {
            if (isCrashed || currentGear == 0 || isHoldingDownshift)
            {
                stateCoroutine = null;
                yield break;
            }

            if (activeEngineInstance.isValid())
            {
                activeEngineInstance.getPlaybackState(out PLAYBACK_STATE state);
                if (state == PLAYBACK_STATE.STOPPED)
                    break;
            }

            elapsed += Time.deltaTime;
            yield return null;
        }

        if (!isCrashed && !isHoldingDownshift && currentGear == targetGear && currentGear >= 1)
        {
            EventReference steadyRef = GetSafeEvent(steadyEvents, currentGear - 1);
            StartEngineEvent(steadyRef);
        }

        stateCoroutine = null;
    }

    private EventReference GetSafeEvent(EventReference[] array, int index)
    {
        if (array == null || array.Length == 0) return default;
        return array[Mathf.Clamp(index, 0, array.Length - 1)];
    }

    private void PlayShiftOneShot(EventReference[] shiftArray, int index)
    {
        EventReference shiftRef = GetSafeEvent(shiftArray, index);
        if (shiftRef.IsNull) return;

        if (activeShiftOneShot.isValid())
        {
            activeShiftOneShot.stop(FMOD.Studio.STOP_MODE.IMMEDIATE);
            activeShiftOneShot.release();
        }

        activeShiftOneShot = RuntimeManager.CreateInstance(shiftRef);
        if (gameObject != null)
            RuntimeManager.AttachInstanceToGameObject(activeShiftOneShot, gameObject);

        GameAudioSettings.Track(activeShiftOneShot, GameSettings.Volume.Effects);
        activeShiftOneShot.start();
    }

    private void StartEngineEvent(EventReference eventRef)
    {
        if (activeEngineInstance.isValid())
        {
            activeEngineInstance.stop(FMOD.Studio.STOP_MODE.ALLOWFADEOUT);
            activeEngineInstance.release();
        }

        if (eventRef.IsNull) return;

        activeEngineInstance = RuntimeManager.CreateInstance(eventRef);
        if (gameObject != null)
            RuntimeManager.AttachInstanceToGameObject(activeEngineInstance, gameObject);

        GameAudioSettings.Track(activeEngineInstance, GameSettings.Volume.Engine);
        activeEngineInstance.start();
    }

    private void StopOwnInstances(FMOD.Studio.STOP_MODE stopMode)
    {
        if (activeEngineInstance.isValid())
        {
            activeEngineInstance.stop(stopMode);
            activeEngineInstance.release();
            activeEngineInstance.clearHandle();
        }
        if (activeShiftOneShot.isValid())
        {
            activeShiftOneShot.stop(stopMode);
            activeShiftOneShot.release();
            activeShiftOneShot.clearHandle();
        }
        StopSteeringSoundImmediate();
    }

    public void OnCarCrash()
    {
        if (isCrashed) return;
        isCrashed = true;

        ForceStaticSilence();

        if (!crashSoundEvent.IsNull)
        {
            var crash = RuntimeManager.CreateInstance(crashSoundEvent);
            crash.set3DAttributes(RuntimeUtils.To3DAttributes(transform.position));
            GameAudioSettings.Track(crash, GameSettings.Volume.Effects);
            crash.start();
            crash.release();
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (!crashOnCollision || isCrashed) return;

        foreach (ContactPoint contact in collision.contacts)
        {
            if (contact.normal.y < 0.65f)
            {
                float impactKmh = collision.relativeVelocity.magnitude * 3.6f;
                if (impactKmh >= minCrashSpeedKmh || currentGear > 0)
                {
                    OnCarCrash();
                    return;
                }
            }
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (crashOnCollision && !isCrashed && currentGear > 0)
        {
            OnCarCrash();
        }
    }
}
