using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CameraScale : MonoBehaviour
{
    public delegate void ScreenChanged();
    public static event ScreenChanged OnScreenChanged;
    Vector2 screenBounds;
    public float sceneWidth = 10;

    private void Update()
    {
        Vector2 currentBounds = new Vector2(Screen.width, Screen.height);
        if (screenBounds != currentBounds)
        {
            OnScreenChanged?.Invoke();
            Debug.Log("Screen Dimensions Changed");
            //UpdateScale();
        }
        screenBounds = currentBounds;
    }

    void UpdateScale() 
    {
        float unitsPerPixel = sceneWidth / Screen.width;

        float desiredHalfHeight = 0.5f * unitsPerPixel * Screen.height;

        Camera.main.orthographicSize = desiredHalfHeight;
    }
}
