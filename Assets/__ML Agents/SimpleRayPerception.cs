using System.Collections;
using System.Collections.Generic;
using Unity.Burst.CompilerServices;
using UnityEngine;
using UnityEngine.PlayerLoop;

public class SimpleRayPerception : MonoBehaviour
{
    public bool runWithUpdate = true;
    public int segments = 8;
    public float radius = 1;
    public LayerMask mask;
    RaycastHit[] sphereCasts;

    private void Awake()
    {
        sphereCasts = new RaycastHit[segments];
        sphereCasts = CastAround(segments, radius, mask, true);
    }

    private void FixedUpdate()
    {
        if (runWithUpdate)
            sphereCasts = CastAround(segments, radius, mask);
    }

    public RaycastHit[] CastAround(int segments, float radius, LayerMask mask, bool debug = false) 
    {
        
        for(int i = 0; i < segments; i++) 
        {
            float angle = i * 360 / segments;
            if (debug) 
            {
                Debug.Log("target angle: " + angle);
            }
            RaycastHit hit;
            if (SphereCastInAngle(angle, radius, out hit, mask))
                sphereCasts[i] = hit;
        }
        return sphereCasts;
    }

    bool SphereCastInAngle(float angle, float radius, out RaycastHit hit, LayerMask mask) 
    {
        float convertedAngle = Mathf.Deg2Rad * angle;
        Vector3 direction = new Vector3 (Mathf.Cos(convertedAngle), Mathf.Sin(convertedAngle), 0f);
        bool hitSomething = Physics.SphereCast(transform.position, radius, direction, out hit, 100, mask);
        if (hitSomething)
            Debug.DrawLine(transform.position, hit.point);
        else
            Debug.DrawRay(transform.position, direction);
        return hitSomething;
    }

    public Vector3 GetTarget(int index) 
    {
        if (sphereCasts[index].transform != null)
        {
            return sphereCasts[index].transform.root.position;
        }
        return new Vector3(0,0,0);
    }

    public Vector3 GetPoint(int index)
    {
        if (sphereCasts[index].transform != null)
        {
            return sphereCasts[index].point;
        }
        return new Vector3(0, 0, 0);
    }
}
