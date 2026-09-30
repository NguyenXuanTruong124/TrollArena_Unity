using UnityEngine;

public struct PredictedMovementState
{
    public uint sequence;
    public Vector3 position; 
    public PredictedMovementState(uint sequence, Vector3 position)
    {
        this.sequence = sequence;
        this.position = position;
    }
}
