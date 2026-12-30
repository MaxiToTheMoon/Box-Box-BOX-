using System.Collections;
using UnityEngine;
using FMODUnity;
using FMOD.Studio;

public class CarSoundEngine : MonoBehaviour
{
    private enum AudioState
    {
        Silence,
        Acc1, Acc2, Acc3, Acc4, Acc5,
        Steady1, Steady2, Steady3, Steady4, Steady5,
        Dec1, Dec2, Dec3, Dec4, Dec5,
        Crashed
    }

    [Header("Car Reference (auto-found if left empty)")]
    [SerializeField] private CarHandler carHandler;

    [Header("Acceleration Events (0 = acc1 [0->10] ... 4 = acc5 [40->50])")]
    [SerializeField] private EventReference[] accelerationEvents;

    [Header("Steady Loop Events (0 = steady at 1 ... 4 = steady at 5)")]
    [SerializeField] private EventReference[] steadyEvents;

    [Header("Deceleration Events (0 = dec 1 to 0, 1 = dec 2 to 1, 2 = dec 3 to 2, 3 = dec 4 to 3, 4 = dec 5 to 4)")]
    [SerializeField] private EventReference[] decelerationEvents;

    [Header("Steering Audio (A = Left, D = Right)")]
    [SerializeField] private EventReference steerLeftEvent;
    [SerializeField] private EventReference steerRightEvent;

    [Header("Horn Audio (T = Honk)")]
    [SerializeField] private EventReference hornEvent;

    [Header("Crash Audio")]
    [SerializeField] private EventReference crashSoundEvent;
    [SerializeField] private bool crashOnCollision = true;
    [SerializeField] private float minCrashSpeed = 2.0f;

    [Header("Bank Name")]
    [SerializeField] private string engineBankName = "updated sound of the engine";

    [Header("Thresholds (in CarHandler.CurrentSpeed units: 10, 20, 30, 40, 50)")]
    [SerializeField] private float steadyTolerance = 0.25f;
    [SerializeField] private float zeroSpeedThreshold = 0.1f;
    [SerializeField] private bool enableDebugLogs = false;

    private AudioState currentState = AudioState.Silence;
    private int currentSteerDirection = 0; // -1 = Left, 0 = None, 1 = Right

    private EventInstance activeEngineInstance;
    private EventInstance activeSteerInstance;

    public int CurrentGear => carHandler != null ? carHandler.currentGear : 0;
    public string CurrentGearLabel => CurrentGear == 0 ? "F" : CurrentGear.ToString();

    void Start()
    {
        AudioListener.pause = false;
        if (Time.timeScale == 0f) Time.timeScale = 1f;

        if (carHandler == null)
            carHandler = GetComponentInParent<CarHandler>();
        if (carRigidbody == null)
            carRigidbody = GetComponentInParent<Rigidbody>();

        if (carHandler == null)
            carHandler = FindFirstObjectByType<CarHandler>();

        currentState = AudioState.Silence;
        currentSteerDirection = 0;

        StartCoroutine(WaitForFMODReady());
    }

    private IEnumerator WaitForFMODReady()
    {
        while (!RuntimeManager.IsInitialized)
            yield return null;

        if (!string.IsNullOrEmpty(engineBankName) && !RuntimeManager.HasBankLoaded(engineBankName))
            RuntimeManager.LoadBank(engineBankName, true);

        while (RuntimeManager.AnySampleDataLoading())
            yield return null;

        GameAudioSettings.Apply();
    }

    void OnDestroy()
    {
        StopAllOwnInstances(FMOD.Studio.STOP_MODE.IMMEDIATE);
    }

    void Update()
    {
        if (currentState == AudioState.Crashed || carHandler == null) return;
        if (PauseMenuController.BlockDrivingInput || Time.timeScale == 0f || SceneFader.Instance.IsTransitioning || isCrashed) return;

        int gear = Mathf.Clamp(carHandler.currentGear, 0, 5);
        float speed = carHandler.CurrentSpeed;
        bool isBraking = Input.GetMouseButton(1) || Input.GetKey(KeyCode.DownArrow);

        AudioState desiredState = EvaluateState(gear, speed, isBraking);

        if (desiredState != currentState)
        {
            TransitionToState(currentState, desiredState, gear, speed);
            currentState = desiredState;
        }

        HandleSteeringAudio(speed);
        HandleHornAudio();
    }

    private AudioState EvaluateState(int gear, float speed, bool isBraking)
    {
        // Resting at F (gear 0) or stopped at 0 -> ALWAYS silence
        if (gear <= 0 || speed <= zeroSpeedThreshold)
        {
            // Only start Acc1 right as player shifts into gear 1 from 0
            if (gear == 1 && !isBraking)
                return AudioState.Acc1;

            return AudioState.Silence;
        }

        // Right-click held -> Deceleration matching the EXACT currentGear from CarHandler
        if (isBraking)
        {
            return DecStateForGear(gear);
        }

        // Not braking -> Steady if at gear's max speed (10, 20, 30, 40, 50), otherwise Acc for this gear
        float targetSpeed = gear * 10f;
        if (speed >= targetSpeed - steadyTolerance)
            return SteadyStateForGear(gear);

        return AccStateForGear(gear);
    }

    private void TransitionToState(AudioState fromState, AudioState toState, int gear, float speed)
    {
        if (enableDebugLogs)
            Debug.Log($"[CarSoundEngine] {fromState} -> {toState} | gear = {gear} | speed = {speed:F2}");

        if (toState == AudioState.Silence)
        {
            StopAllOwnInstances(FMOD.Studio.STOP_MODE.IMMEDIATE);
            return;
        }

        if (IsSteady(toState, out int steadyGear))
        {
            StartEngineEvent(GetSafeEvent(steadyEvents, steadyGear - 1), FMOD.Studio.STOP_MODE.ALLOWFADEOUT);
            return;
        }

        if (IsAcc(toState, out int accGear))
        {
            StartEngineEvent(GetSafeEvent(accelerationEvents, accGear - 1), FMOD.Studio.STOP_MODE.ALLOWFADEOUT);
            return;
        }

        if (IsDec(toState, out int decGear))
        {
            StartEngineEvent(GetSafeEvent(decelerationEvents, decGear - 1), FMOD.Studio.STOP_MODE.ALLOWFADEOUT);
        }
    }

    private AudioState AccStateForGear(int gear)
    {
        switch (gear)
        {
            case 1: return AudioState.Acc1;
            case 2: return AudioState.Acc2;
            case 3: return AudioState.Acc3;
            case 4: return AudioState.Acc4;
            default: return AudioState.Acc5;
        }
    }

    private AudioState SteadyStateForGear(int gear)
    {
        switch (gear)
        {
            case 1: return AudioState.Steady1;
            case 2: return AudioState.Steady2;
            case 3: return AudioState.Steady3;
            case 4: return AudioState.Steady4;
            default: return AudioState.Steady5;
        }
    }

    private AudioState DecStateForGear(int gear)
    {
        switch (gear)
        {
            case 1: return AudioState.Dec1;
            case 2: return AudioState.Dec2;
            case 3: return AudioState.Dec3;
            case 4: return AudioState.Dec4;
            default: return AudioState.Dec5;
        }
    }

    private bool IsSteady(AudioState state, out int gear)
    {
        switch (state)
        {
            case AudioState.Steady1: gear = 1; return true;
            case AudioState.Steady2: gear = 2; return true;
            case AudioState.Steady3: gear = 3; return true;
            case AudioState.Steady4: gear = 4; return true;
            case AudioState.Steady5: gear = 5; return true;
            default: gear = 0; return false;
        }
    }

    private bool IsAcc(AudioState state, out int gear)
    {
        switch (state)
        {
            case AudioState.Acc1: gear = 1; return true;
            case AudioState.Acc2: gear = 2; return true;
            case AudioState.Acc3: gear = 3; return true;
            case AudioState.Acc4: gear = 4; return true;
            case AudioState.Acc5: gear = 5; return true;
            default: gear = 0; return false;
        }
    }

    private bool IsDec(AudioState state, out int gear)
    {
        switch (state)
        {
            case AudioState.Dec1: gear = 1; return true;
            case AudioState.Dec2: gear = 2; return true;
            case AudioState.Dec3: gear = 3; return true;
            case AudioState.Dec4: gear = 4; return true;
            case AudioState.Dec5: gear = 5; return true;
            default: gear = 0; return false;
        }
    }

    private void HandleSteeringAudio(float speed)
    {
        if (speed <= zeroSpeedThreshold)
        {
            if (activeSteerInstance.isValid())
                StopSteeringSoundImmediate();
            return;
        }

        if (Input.GetKeyDown(KeyCode.A))
        {
            currentSteerDirection = -1;
            StartSteeringSound(steerLeftEvent);
        }
        else if (Input.GetKeyDown(KeyCode.D))
        {
            currentSteerDirection = 1;
            EventReference rightRef = steerRightEvent.IsNull ? steerLeftEvent : steerRightEvent;
            StartSteeringSound(rightRef);
        }
    }

    private void HandleHornAudio()
    {
        if (Input.GetKeyDown(KeyCode.T) && !hornEvent.IsNull)
            RuntimeManager.PlayOneShot(hornEvent, transform.position);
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

    private EventReference GetSafeEvent(EventReference[] array, int index)
    {
        if (array == null || array.Length == 0) return default;
        return array[Mathf.Clamp(index, 0, array.Length - 1)];
    }

    private void StartEngineEvent(EventReference eventRef, FMOD.Studio.STOP_MODE stopMode)
    {
        if (activeEngineInstance.isValid())
        {
            activeEngineInstance.stop(stopMode);
            activeEngineInstance.release();
            activeEngineInstance.clearHandle();
        }

        if (eventRef.IsNull) return;

        activeEngineInstance = RuntimeManager.CreateInstance(eventRef);
        RuntimeManager.AttachInstanceToGameObject(activeEngineInstance, gameObject);
        activeEngineInstance.start();
    }

    private void StopAllOwnInstances(FMOD.Studio.STOP_MODE stopMode)
    {
        if (activeEngineInstance.isValid())
        {
            activeEngineInstance.stop(stopMode);
            activeEngineInstance.release();
            activeEngineInstance.clearHandle();
        }
        StopSteeringSoundImmediate();
    }

    public void OnCarCrash()
    {
        if (currentState == AudioState.Crashed) return;
        currentState = AudioState.Crashed;

        StopAllOwnInstances(FMOD.Studio.STOP_MODE.IMMEDIATE);

        if (!crashSoundEvent.IsNull)
        {
            var crash = RuntimeManager.CreateInstance(crashSoundEvent);
            crash.set3DAttributes(RuntimeUtils.To3DAttributes(transform.position));
            GameAudioSettings.Track(crash, GameSettings.Volume.Effects);
            crash.start();
            crash.release();
        }
    }

    public void ResetAfterRespawn()
    {
        StopAllOwnInstances(FMOD.Studio.STOP_MODE.IMMEDIATE);
        currentState = AudioState.Silence;
        currentSteerDirection = 0;
    }


    private void OnCollisionEnter(Collision collision)
    {
        if (!crashOnCollision || currentState == AudioState.Crashed) return;

        foreach (ContactPoint contact in collision.contacts)
        {
            if (contact.normal.y < 0.65f)
            {
                float impactSpeed = collision.relativeVelocity.magnitude;
                if (impactSpeed >= minCrashSpeed || (carHandler != null && carHandler.CurrentSpeed > zeroSpeedThreshold))
                {
                    OnCarCrash();
                    return;
                }
            }
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (crashOnCollision && currentState != AudioState.Crashed && carHandler != null && carHandler.CurrentSpeed > zeroSpeedThreshold)
        {
            OnCarCrash();
        }
    }
}
