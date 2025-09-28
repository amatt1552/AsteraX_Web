using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Renderer))]
public class ScaleSpriteToFillOrthographicCamera : MonoBehaviour
{
    [Header("Set in Inspector")]
    [Tooltip("If the camToMatch is not orthographic, this code will do nothing.")]
    public Camera camToMatch;

    private void Start()
    {
        Rescale();
    }

    private void OnEnable()
    {
        CameraScale.OnScreenChanged += Rescale;
    }
    private void OnDisable()
    {
        CameraScale.OnScreenChanged -= Rescale;
    }
    // Use this for initialization
    void Rescale()
    {
        // The camera must be Orthographic for this to work.
        if (camToMatch == null || !camToMatch.orthographic)
        {
            return;
        }

        transform.localScale = Vector3.one;
        Renderer rend = GetComponent<Renderer>();
        Vector3 baseSize = rend.bounds.size;
        Vector3 camSize = baseSize;
        camSize.y = camToMatch.orthographicSize * 2;
        camSize.x = camSize.y * camToMatch.aspect;

        // This makes use of the Vector3Extensions.ComponentDivide extension method
        Vector3 scale = camSize.ComponentDivide(baseSize);

        transform.localScale = scale;
    }
}
