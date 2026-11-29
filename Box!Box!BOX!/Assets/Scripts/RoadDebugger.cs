using UnityEngine;

public class RoadDebugger : MonoBehaviour
{
    [SerializeField] Renderer roadRenderer;

    void Start()
    {
        Bounds bounds = roadRenderer.bounds;

        float roadLeft = bounds.min.x;
        float roadWidth = bounds.size.x;

        float laneWidth = roadWidth / 3f;

        float lane1 = roadLeft + laneWidth * 0.5f;
        float lane2 = roadLeft + laneWidth * 1.5f;
        float lane3 = roadLeft + laneWidth * 2.5f;

        Debug.Log("Larghezza strada: " + roadWidth);

        Debug.Log("Corsia sinistra: " + lane1);
        Debug.Log("Corsia centrale: " + lane2);
        Debug.Log("Corsia destra: " + lane3);
        Debug.Log("Centro strada X: " + bounds.center.x);
        Debug.Log("Inizio strada X: " + bounds.min.x);
        Debug.Log("Fine strada X: " + bounds.max.x);
    }
}