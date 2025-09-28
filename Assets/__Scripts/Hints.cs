using System.Collections;
using System.Collections.Generic;
using UnityEngine;
[System.Serializable]
public class Hints
{
	public string[] hints;
	public string GetRandomHint()
	{
		return hints [Random.Range(0, hints.Length)];
	}
	
}
