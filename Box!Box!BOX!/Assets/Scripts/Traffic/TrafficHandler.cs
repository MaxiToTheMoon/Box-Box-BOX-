using System.Collections;
using Unity.VisualScripting;
using UnityEngine;

public class TrafficHandler : MonoBehaviour
{   
    [SerializeField] CarHandler carHandler;

    //Collision detection
    [SerializeField] LayerMask otherCarsLayerMask;
    [SerializeField] BoxCollider boxCollider;
    RaycastHit[] raycastHits = new RaycastHit[1];
    bool isCarAhead = false;

    //lanes
    int drivingLane = 0;
    float targetSpeed = 20f;

    //timing
    WaitForSeconds wait = new WaitForSeconds(0.2f);

    private Coroutine updateCoroutine;

    private void Awake()
    {
        if(CompareTag("Player"))
        {
            enabled = false;
            Destroy(this);
        }
    }

    // Update is called once per frame
    void Update()
    {
        float desiredPositionX =
            Utils.TrafficLanes[drivingLane].xPosition;

        float difference = desiredPositionX - transform.position.x;

        float steerInput = difference * Mathf.Sign(transform.right.x);

        float accelerationInput = isCarAhead ? -1f : 1f;

        carHandler.SetInput(new Vector2(steerInput, accelerationInput));
    }

    IEnumerator UpdateLessOftenCO()
    {
        while (true)
        {
            isCarAhead = CheckIfOtherCarsAhead();
            yield return wait;
        }
    }

    bool CheckIfOtherCarsAhead()
    {
        boxCollider.enabled = false;
        float detectionDistance = Mathf.Max(6f, carHandler.CurrentSpeed * 0.7f);
        int numberOfHits = Physics.BoxCastNonAlloc(transform.position, Vector3.one *0.25f, transform.forward, raycastHits, Quaternion.identity, detectionDistance, otherCarsLayerMask);
        boxCollider.enabled = true;

        if(numberOfHits > 0)
            return true;

        return false;
    }

    private void OnEnable()
    {
        carHandler.SetTrafficSpeed(targetSpeed);

        updateCoroutine = StartCoroutine(UpdateLessOftenCO());
    }

    private void OnDisable()
    {
        if (updateCoroutine != null)
        {
            StopCoroutine(updateCoroutine);
            updateCoroutine = null;
        }
    }

    public void ConfigureDirection(int laneIndex, float speed)
    {
        drivingLane = laneIndex;
        targetSpeed = speed;
        bool opposite = Utils.TrafficLanes[laneIndex].oppositeDirection;

        // Ruota l'auto se deve viaggiare in direzione opposta
        transform.rotation = Quaternion.Euler(
            0f,
            opposite ? 180f : 0f,
            0f
        );
    }
}
