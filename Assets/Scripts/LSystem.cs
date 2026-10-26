using System.Collections.Generic;
using DefaultNamespace;
using UnityEngine;

public class LSystem : MonoBehaviour
{
	private float angle = 40.0f;
	private readonly string axiom = "X";
	private string currentString = "";
	private bool isGenerating;
	private float length = 5.0f;
	private readonly int n = 6;
	private readonly Dictionary<char, string> rules = new();

	private readonly Stack<TransformInfo> transformStack = new();

	// Start is called once before the first execution of Update after the MonoBehaviour is created
	private void Start()
	{
		angle = 25f;
		length = 10.0f;
		// axiom : x, n= 6
		rules.Add('X', "F+[[X]-X]-F[-FX]+X");
		rules.Add('F', "FF");
		currentString = axiom;
		for (var genNum = 0; genNum < n; genNum++) GenChar();
		DrawChar();
	}

	private void GenChar()
	{
		var newString = "";
		var stringChar = currentString.ToCharArray();
		for (var i = 0; i < stringChar.Length; i++)
		{
			var currentChar = stringChar[i];
			if (rules.ContainsKey(currentChar))
				newString += rules[currentChar];
			else
				newString += currentChar.ToString();
		}

		currentString = newString;
		Debug.Log(currentString);
	}

	private void DrawChar()
	{
		var stringChar = currentString.ToCharArray();
		for (var i = 0; i < stringChar.Length; i++)
		{
			var curChar = stringChar[i];
			if (curChar == 'F')
			{
				// move forward
				var initPosition = transform.position;
				transform.Translate(Vector3.up * length);
				Debug.DrawLine(initPosition, transform.position, Color.white, 10000.0f, false); //
			}
			else if (curChar == '+') // 회전
			{
				transform.Rotate(new Vector3(Random.Range(-angle, angle), Random.Range(-angle, angle),
					Random.Range(-angle, angle)));
			}
			else if (curChar == '-') // 회전
			{
				transform.Rotate(new Vector3(Random.Range(angle, -angle), Random.Range(angle, -angle),
					Random.Range(angle, -angle)));
			}
			else if (curChar == '[')
			{
				var ti = new TransformInfo();
				ti.position = transform.position;
				ti.rotation = transform.rotation;
				transformStack.Push(ti);
			}
			else if (curChar == ']')
			{
				var ti = transformStack.Pop();
				transform.position = ti.position;
				transform.rotation = ti.rotation;
			}
		}

		isGenerating = false;
	}
}