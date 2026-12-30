using UnityEngine;

public static class Utils
{
    public struct TrafficLane
    {
        public float xPosition;
        public bool oppositeDirection;

        public TrafficLane(float x, bool opposite)
        {
            xPosition = x;
            oppositeDirection = opposite;
        }
    }

    public static readonly TrafficLane[] TrafficLanes =
    {
        new TrafficLane(0.74f, false),  // Corsia 1
        new TrafficLane(1.33f, false),  // Corsia 2
        new TrafficLane(-0.94f, true),  // Corsia 3
        new TrafficLane(-1.56f, true)   // Corsia 4
    };
}