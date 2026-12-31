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
        Dec,
        Crashed
    }

    [Header("Car Reference (auto-found if left empty)")]
    [SerializeField] private CarHandler carHandler;

    [Header("Acceleration Events (0 = acc1 [0->40] ... 4 = acc5 [145->180])")]
    [SerializeField] private EventReference[] accelerationEvents;

    [Header("Steady Loop Events (0 = steady at 1 ... 4 = steady at 5)")]
    [SerializeField] private EventReference[] steadyEvents;

    [Header("Single Master Deceleration Event (Timeline: car_dec_master_40s.wav)")]
    [SerializeField] private EventReference decelerationEvent;

    [Header("Deceleration Checkpoints (seconds matching 180, 145, 105, 70, 40, 0 km/h)")]
    [SerializeField] private float[] decCheckpointTimes = { 0f, 3f, 6f, 9f, 12f, 40f };

    [Header("Manual Gear Shift Trigger (Shift key)")]
    [SerializeField] private EventReference gearShiftEvent;

    [Header("Green Shift Arrow Cue")]
    [SerializeField] private EventReference gearReadyEvent;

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

    [Header("Gear Max Speeds (km/h) & Thresholds")]
    [SerializeField] private float[] gearMaxSpeeds = { 40f, 70f, 105f, 145f, 180f };
    [SerializeField] private float speedToKmhMultiplier = 3.6f;
    [SerializeField] private float steadyTolerance = 1.5f;
    [SerializeField] private float steadyEnterDelay = 0.25f;
    [SerializeField] private float zeroSpeedThreshold = 0.1f;
    [SerializeField] private float coastingDecPitch = 1.0f;
    [SerializeField] private float brakingDecPitch = 1.18f;
    [SerializeField] private bool enableDebugLogs = false;

    private AudioState currentState = AudioState.Silence;
    private int currentSteerDirection = 0; // -1 = Left, 0 = None, 1 = Right
    private int lastGear = 0;
    private float atMaxSpeedTimer = 0f;
    private bool gearReadyCuePlayed = false;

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

        if (carHandler == null)
            carHandler = FindFirstObjectByType<CarHandler>();

        currentState = AudioState.Silence;
        currentSteerDirection = 0;
        lastGear = 0;
        atMaxSpeedTimer = 0f;
        gearReadyCuePlayed = false;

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
        if (PauseMenuController.BlockDrivingInput || Time.timeScale == 0f || SceneFader.Instance.IsTransitioning) return;

        int gear = Mathf.Clamp(carHandler.currentGear, 0, 5);
        float rawSpeed = carHandler.CurrentSpeed;
        float speed = rawSpeed * speedToKmhMultiplier;
        bool isAccelerating = Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow);
        bool isBraking = Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow) || Input.GetMouseButton(1);

        HandleGearShiftAudio(gear);

        AudioState desiredState = EvaluateState(gear, speed, isAccelerating, isBraking);

        if (desiredState != currentState)
        {
            TransitionToState(currentState, desiredState, gear, rawSpeed, speed);
            currentState = desiredState;
        }

        // Play deceleration at normal pitch when coasting, slightly faster when actively braking
        if (activeEngineInstance.isValid())
        {
            float targetPitch = 1.0f;
            if (currentState == AudioState.Dec)
                targetPitch = isBraking ? brakingDecPitch : coastingDecPitch;

            activeEngineInstance.setPitch(targetPitch);
        }

        HandleSteeringAudio(speed);
        HandleHornAudio();
    }

    private void HandleGearShiftAudio(int gear)
    {
        if (gear > lastGear && !gearShiftEvent.IsNull)
        {
            var shift = RuntimeManager.CreateInstance(gearShiftEvent);
            shift.set3DAttributes(RuntimeUtils.To3DAttributes(transform.position));
            GameAudioSettings.Track(shift, GameSettings.Volume.Effects);
            shift.start();
            shift.release();
        }

        if (gear != lastGear)
        {
            atMaxSpeedTimer = 0f;
            gearReadyCuePlayed = false;
        }

        lastGear = gear;
    }

    private float GetGearMaxSpeed(int gear)
    {
        if (gearMaxSpeeds == null || gearMaxSpeeds.Length == 0)
            return gear * 40f;

        return gearMaxSpeeds[Mathf.Clamp(gear - 1, 0, gearMaxSpeeds.Length - 1)];
    }

    private int GetDecStartMs(float speed)
    {
        // Speeds ordered descending: 180, 145, 105, 70, 40, 0
        float[] speeds = {
            GetGearMaxSpeed(5),
            GetGearMaxSpeed(4),
            GetGearMaxSpeed(3),
            GetGearMaxSpeed(2),
            GetGearMaxSpeed(1),
            0f
        };

        float[] times = (decCheckpointTimes != null && decCheckpointTimes.Length == 6)
            ? decCheckpointTimes
            : new float[] { 0f, 3f, 6f, 9f, 12f, 40f };

        if (speed >= speeds[0]) return Mathf.RoundToInt(times[0] * 1000f);
        if (speed <= speeds[5]) return Mathf.RoundToInt(times[5] * 1000f);

        for (int i = 0; i < 5; i++)
        {
            if (speed <= speeds[i] && speed >= speeds[i + 1])
            {
                float t = Mathf.InverseLerp(speeds[i], speeds[i + 1], speed);
                return Mathf.RoundToInt(Mathf.Lerp(times[i], times[i + 1], t) * 1000f);
            }
        }

        return 0;
    }

    private AudioState EvaluateState(int gear, float speed, bool isAccelerating, bool isBraking)
    {
        // Resting at F (gear 0) and fully stopped -> ALWAYS silence
        if (gear <= 0 && speed <= zeroSpeedThreshold)
        {
            atMaxSpeedTimer = 0f;
            gearReadyCuePlayed = false;
            return AudioState.Silence;
        }

        // Stopped at 0 -> only start Acc1 when holding W / Up Arrow in gear 1+
        if (speed <= zeroSpeedThreshold)
        {
            atMaxSpeedTimer = 0f;
            gearReadyCuePlayed = false;
            if (isAccelerating && !isBraking)
                return AudioState.Acc1;

            return AudioState.Silence;
        }

        // Braking OR releasing W / Up Arrow -> single unbroken continuous Dec track
        if (isBraking || !isAccelerating)
        {
            atMaxSpeedTimer = 0f;
            gearReadyCuePlayed = false;
            return AudioState.Dec;
        }

        // Holding W / Up Arrow -> play green arrow cue once, wait steadyEnterDelay, then Steady
        float targetSpeed = GetGearMaxSpeed(gear);
        if (speed >= targetSpeed - steadyTolerance)
        {
            if (!gearReadyCuePlayed && gear < 5 && !gearReadyEvent.IsNull)
            {
                gearReadyCuePlayed = true;
                var cue = RuntimeManager.CreateInstance(gearReadyEvent);
                cue.set3DAttributes(RuntimeUtils.To3DAttributes(transform.position));
                GameAudioSettings.Track(cue, GameSettings.Volume.Effects);
                cue.start();
                cue.release();
            }

            atMaxSpeedTimer += Time.deltaTime;
            if (atMaxSpeedTimer >= steadyEnterDelay)
                return SteadyStateForGear(gear);
        }
        else
        {
            atMaxSpeedTimer = 0f;
            gearReadyCuePlayed = false;
        }

        return AccStateForGear(gear);
    }

    private void TransitionToState(AudioState fromState, AudioState toState, int gear, float rawSpeed, float speed)
    {
        if (enableDebugLogs)
            Debug.Log($"[CarSoundEngine] {fromState} -> {toState} | gear = {gear} | rawSpeed = {rawSpeed:F2} | kmh = {speed:F2}");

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

        if (toState == AudioState.Dec)
        {
            int startMs = GetDecStartMs(speed);
            if (enableDebugLogs)
                Debug.Log($"[CarSoundEngine] Dec checkpoint: {startMs / 1000f:F2}s for {speed:F1} km/h");

            StartEngineEvent(decelerationEvent, FMOD.Studio.STOP_MODE.ALLOWFADEOUT, startMs);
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

    private void StartEngineEvent(EventReference eventRef, FMOD.Studio.STOP_MODE stopMode, int startMs = 0)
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

        if (startMs > 0)
        {
            FMOD.RESULT res = activeEngineInstance.setTimelinePosition(startMs);
            if (enableDebugLogs)
                Debug.Log($"[CarSoundEngine] setTimelinePosition({startMs} ms) -> {res}");
        }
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
        lastGear = 0;
        atMaxSpeedTimer = 0f;
        gearReadyCuePlayed = false;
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
