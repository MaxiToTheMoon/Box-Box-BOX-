using System;
using System.Runtime.CompilerServices;
using TMPro;
using Unity.IO.LowLevel.Unsafe;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.XR;
using System.Collections;
using System.Data;


public class CarHandler : MonoBehaviour
{
  [SerializeField] Rigidbody rb;
	[SerializeField] Transform gameModel;

	[SerializeField] ExplodeHandler explodeHandler;
    bool isExploded = false;
    float carStartPositionX;
    float carStartPositionY;

    [SerializeField] float accelerationMultiplier = 3f;
		[SerializeField] float decelerationMultiplier = 15f;
		[SerializeField] float steerMultiplier = 5f;
		[SerializeField] float maxSteerVelocity = 2f;

		[Header("Impostazioni Marce")]
		public int currentGear = 0;
		public int maxGear = 5;
		[SerializeField] float[] maxSpeedPerGear = new float[] { 10f, 20f, 30f, 40f, 50f };
		[SerializeField] float[] accelerationPerGear = Array.Empty<float>();
		[SerializeField] float idleStartBoost = 10f;

	//Input
	Vector2 input = Vector2.zero;

	//Stats
	float carStartPositionZ;
	float distanceTravelled = 0;
	public float DistanceTravelled => distanceTravelled;
	public float CurrentSpeed => Mathf.Max(0f, Vector3.Dot(rb.linearVelocity, rb.transform.forward));


  //Respawn
  [SerializeField] float respawnDelay = 1.5f;

    [SerializeField] float respawnProtectionTime = 1.5f;
    bool isRespawnProtected = false;

    bool isPlayer = true;
	bool isTrafficCar = false;

  void Start()
  {
		isPlayer = CompareTag("Player");

    carStartPositionZ = transform.position.z;
		carStartPositionX = transform.position.x;
		carStartPositionY = transform.position.y;
  }

  void Update()
	{
		if (isExploded)
			return;
		//rotate car model when turning
		gameModel.localRotation = Quaternion.Euler(0, rb.linearVelocity.x * 5, 0);

		//Update distance travelled
		distanceTravelled = transform.position.z - carStartPositionZ;
	}

  void FixedUpdate()
  {
		if (isExploded)
		{
				//rb.linearDamping = 0;
				rb.linearDamping = rb.linearVelocity.z * 0.02f;
				//rb.linearVelocity = new Vector3(0, 0, 0);
				rb.linearDamping = Mathf.Clamp(rb.linearDamping, 1.5f, 10);

				rb.MovePosition(Vector3.Lerp(transform.position, new Vector3(carStartPositionX, carStartPositionY, transform.position.z), Time.deltaTime * 0.9f));
				return;
		}

		// Frenata
    if (input.y < -0.01f)
      Break();
    else if (currentGear > 0 && (input.y > 0f || isTrafficCar))
      Accelerate();
    else
      rb.linearDamping = currentGear > 0 ? 0.15f : 0.5f;

		Steer();

		AutoDownshift();

		float forwardSpeed = Vector3.Dot(
				rb.linearVelocity,
				rb.transform.forward
		);

		if (forwardSpeed < 0f)
		{
				rb.linearVelocity -= rb.transform.forward * forwardSpeed;
		}
  }

	private void Accelerate()
	{
		rb.linearDamping = 0f;
		int gearIndex = Mathf.Clamp(currentGear - 1, 0, maxSpeedPerGear.Length - 1);
		float currentMaxVelocity = maxSpeedPerGear[gearIndex];

		float forwardSpeed = Vector3.Dot(
				rb.linearVelocity,
				rb.transform.forward
		);

		if (forwardSpeed >= currentMaxVelocity)
				return;

		float currentAcceleration = !isTrafficCar && gearIndex < accelerationPerGear.Length
			? accelerationPerGear[gearIndex]
			: accelerationMultiplier;

		if (currentGear == 1 && forwardSpeed < 2f)
    	currentAcceleration += idleStartBoost;

		rb.AddForce(currentAcceleration * 1f * rb.transform.forward, ForceMode.Acceleration);
	}

	private void Break()
	{
		float forwardSpeed = Vector3.Dot(
				rb.linearVelocity,
				rb.transform.forward
		);

		if (forwardSpeed <= 0f) return;

		rb.linearDamping = 0.2f;
		rb.AddForce(decelerationMultiplier * input.y * rb.transform.forward, ForceMode.Acceleration);
	}

	private void Steer()
	{
		if (Math.Abs(input.x) > 0.01f)
		{
			float speedBaseSteerLimit = CurrentSpeed / 5f;
			speedBaseSteerLimit = Mathf.Clamp01(speedBaseSteerLimit);

			float steeringAcceleration = isPlayer ? steerMultiplier * 1.25f : steerMultiplier;
			rb.AddForce(steeringAcceleration * speedBaseSteerLimit * input.x * rb.transform.right, ForceMode.Acceleration);

			float normalizedX = rb.linearVelocity.x / maxSteerVelocity;
			normalizedX = Mathf.Clamp(normalizedX, -1.0f, 1.0f);

			rb.linearVelocity = new Vector3(normalizedX * maxSteerVelocity, 0, rb.linearVelocity.z);
		}
		else
		{
			// Reduce lateral drift after releasing steering without changing forward speed.
			float lateralDamping = isPlayer ? 5f : 3f;
			rb.linearVelocity = Vector3.Lerp(rb.linearVelocity, new Vector3(0, 0, rb.linearVelocity.z), Time.fixedDeltaTime * lateralDamping);
		}
	}

	public void SetInput(Vector2 inputVector)
	{
		input = Vector2.ClampMagnitude(inputVector, 1f);
	}

	public void SetTrafficSpeed(float newMaxSpeed)
	{
		isTrafficCar = true;

		currentGear = 1;
		maxGear = 1;

		maxSpeedPerGear = new float[] {newMaxSpeed};

		rb.linearVelocity = Vector3.zero;
    rb.angularVelocity = Vector3.zero;
	}

	public bool CanShiftUp =>
		currentGear < maxGear &&
		(currentGear <= 0 || CurrentSpeed >= maxSpeedPerGear[currentGear - 1]);

	public void ShiftUp()
	{
		if (CanShiftUp)
			currentGear++;
	}

	private void AutoDownshift()
  {
		if (isTrafficCar) return;

    if (currentGear <= 0) return;

    if (currentGear > 1)
    {
      float previousGearMaxSpeed = maxSpeedPerGear[currentGear - 2];
            
      if (rb.linearVelocity.z < previousGearMaxSpeed - 1f)
        currentGear--;
    }
    else if (currentGear == 1 && rb.linearVelocity.z < 1f && input.y < -0.01f)
    	currentGear = 0;
	}


	float EXPLOSION_SPEED_THRESHOLD = 15f;
    private void OnCollisionEnter(Collision collision)
    {
			// Ignora le collisioni con i bordi della strada
			if (collision.collider.CompareTag("RoadBarrier"))
				return;

			if(!isPlayer){
				if(collision.transform.root.CompareTag("Untagged"))
					return;
				if(collision.transform.root.CompareTag("TrafficCar"))
					return;
			}

        StartExplosion(forceFullExplosion: false);
    }

    public void TrySelfDestruct()
    {
        if (isPlayer)
            StartExplosion(forceFullExplosion: true);
    }

    private void StartExplosion(bool forceFullExplosion)
    {
        if (isExploded || isRespawnProtected || explodeHandler == null)
            return;

        Vector3 spawnPosition = new Vector3(
			carStartPositionX,
			carStartPositionY,
			transform.position.z
		);
		
        Vector3 velocity = rb.linearVelocity;
        explodeHandler.Explode(velocity, forceFullExplosion || velocity.magnitude >= EXPLOSION_SPEED_THRESHOLD);
        isExploded = true;

        StartCoroutine(RespawnCar(spawnPosition));

    }

    private IEnumerator RespawnCar(Vector3 spawnPosition)
    {
        yield return new WaitForSeconds(respawnDelay);

        if (isPlayer)
        {
            var nextPhysicsStep = new WaitForFixedUpdate();
            while (HasTrafficAtRespawn(spawnPosition))
                yield return nextPhysicsStep;
        }

        explodeHandler.ResetParts(spawnPosition);

        rb.position = spawnPosition;
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;

        rb.isKinematic = false;

        currentGear = 0;
        isExploded = false;

        var soundEngine = GetComponentInChildren<CarSoundEngine>() ?? FindFirstObjectByType<CarSoundEngine>();
        soundEngine?.ResetAfterRespawn(); //to reload the sound after a crash
        isRespawnProtected = true;

        yield return new WaitForSeconds(respawnProtectionTime);

        isRespawnProtected = false;
    }

    private bool HasTrafficAtRespawn(Vector3 spawnPosition)
    {
        // Include a little longitudinal clearance for traffic approaching the spawn.
        Vector3 halfExtents = new(0.35f, 0.6f, 1.2f);
        foreach (Collider obstacle in Physics.OverlapBox(spawnPosition, halfExtents,
            Quaternion.identity, Physics.AllLayers, QueryTriggerInteraction.Ignore))
        {
            if (obstacle.transform.root.CompareTag("TrafficCar"))
                return true;
        }

        return false;
    }
}
