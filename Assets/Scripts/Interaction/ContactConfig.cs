using System;
using UnityEngine;

[Serializable]
public sealed class ContactConfig
{
    public Vector2 zoneSize = new(0.12f, 0.14f);
    public float minPalmHeight = 0.01f;
    public float maxPalmHeight = 0.09f;
    public float maxPalmAngle = 60f;
    public float enterDelay = 0.3f;
    public float exitDelay = 0.4f;
    public float exitMargin = 0.02f;
    public float invalidPoseDelay = 0.6f;
    public float minControllerHeight = 0.05f;
    public float maxControllerHeight = 0.15f;
}
