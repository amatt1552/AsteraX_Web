using System.Collections;
using System.Collections.Generic;
using System.Xml.Serialization;
using UnityEngine;

public class ObjectInRange : MonoBehaviour
{
    public delegate void InRange(Collider tag);
    public event InRange inRange;
    public delegate void InRangeOnce(Collider tag);
    public event InRangeOnce inRangeOnce;
    public delegate void OutOfRange(Collider tag);
    public event OutOfRange outOfRange;

    public float range = 5;
    public bool debug;
    SphereCollider sphereCollider;
    public string[] ignoredTags;

    private void Awake()
    {
        sphereCollider = GetComponent<SphereCollider>();
        if (sphereCollider != null)
        {
            sphereCollider.radius = range;
            sphereCollider.isTrigger = true;
        }
    }

    private void OnTriggerStay(Collider other)
    {
        if (TagCheck(other))
            return;
        Logger(other, "still in");
        inRange?.Invoke(other);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (TagCheck(other))
            return;
        Logger(other, "entered");
        inRangeOnce?.Invoke(other);
    }

    private void OnTriggerExit(Collider other)
    {
        if (TagCheck(other))
            return;
        Logger(other, "exited");
        outOfRange?.Invoke(other);
    }

    /// <summary>
    /// Steamlines logging message.
    /// </summary>
    /// <param name="other"></param>
    void Logger(Collider other, string status) 
    {
        if (debug) 
        {
            Debug.Log("Object with tag " + other.tag + " " + status + " " + name + "'s trigger");
        }
    }

    /// <summary>
    /// Checks if object should be ignored.
    /// </summary>
    /// <param name="other"></param>
    /// <returns></returns>
    bool TagCheck(Collider other) 
    {
        for (int i = 0; i < ignoredTags.Length; i++)
        {
            if (other.tag == ignoredTags[i])
            {
                return true;
            }
        }
        return false;
    }
}
