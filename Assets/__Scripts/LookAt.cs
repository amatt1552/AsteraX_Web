using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class LookAt : MonoBehaviour
{
	public Transform pivot;
	Vector3 mousePos;
	public int angleMaxDirections = 8;
	void Start ()
	{
		if (pivot == null)
			pivot = transform;
	}

#if !TESTING_AI
	void Update ()
	{
		if (!AsteraX.AIMODE)
		{
			if (Input.touchCount > 0)
			{
				Touch touch = Input.GetTouch(Input.touchCount - 1);

				Vector3 tempPos = Camera.main.ScreenToWorldPoint(touch.position);
				mousePos = new Vector3(tempPos.x, tempPos.y, 0);
			}
			else
			{
				Vector3 tempPos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
				
				mousePos = new Vector3(tempPos.x, tempPos.y, 0);
			}
			if (Time.timeScale != 0)
			{
				Angle(mousePos);
			}
		}
	}
#endif
	void QuatLookAt2D(Vector3 targetPoint, Vector3 axis)
	{
		Vector3 direction = targetPoint - pivot.position;

		pivot.rotation = Quaternion.LookRotation(direction, axis);
	}

	void Angle(Vector3 targetPoint) 
	{
        Vector3 direction = targetPoint - pivot.parent.position;
        Vector3 forward = Vector3.up;
        float angle = Vector3.SignedAngle(direction, forward, Vector3.back);
		//Debug.Log("angle: " + angle);
        pivot.localRotation = Quaternion.Euler(0, 0, angle);
    }

	void LimitedAngle(Vector3 targetPoint)
	{
		bool foundAngle = false;
		Vector3 direction = targetPoint - pivot.parent.position;
		Vector3 forward = Vector3.up;
        float angle = Vector3.SignedAngle(direction, forward, Vector3.back);
		int i = 0;
		while (i < angleMaxDirections)
		{
			float checkedAngle = (float)i / angleMaxDirections * 360;
			float range = 20;


			if ((angle + 180 - checkedAngle) <= range)
			{
				angle = checkedAngle - 180;
				foundAngle = true;
				break;
			}
			i++;
		}
		if (foundAngle)
		{
			pivot.localRotation = Quaternion.Euler(0, 0, angle);
		}
	}
	void TransLookAt2D(Vector3 targetPoint)
	{
		transform.LookAt(pivot, targetPoint);
	}
}
