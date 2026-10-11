using System.Collections.Generic;
using DefaultNamespace;
using UnityEngine;

public class LSystem : MonoBehaviour
{
	private string axiom = "X";
	private int n = 6;
	private float angle = 40.0f;
	private string currentString = "";
	private Dictionary<char, string> rules = new Dictionary<char, string>();
	private Stack<TransformInfo> transformStack = new Stack<TransformInfo>();
	private bool isGenerating = false;
	private float length = 5.0f;
	// Start is called once before the first execution of Update after the MonoBehaviour is created
	void Start()
	{
		angle = 25f;
		length = 10.0f;
		// axiom : x, n= 6
		rules.Add('X', "F+[[X]-X]-F[-FX]+X");
		rules.Add('F', "FF");
		currentString = axiom;
		for (int genNum = 0; genNum < n; genNum++)
		{
			GenChar();
		}
		DrawChar();
	}
	void GenChar()
	{
		string newString = "";
		char[] stringChar = currentString.ToCharArray();
		for (int i = 0; i < stringChar.Length; i++)
		{
			char currentChar = stringChar[i];
			if (rules.ContainsKey(currentChar))
			{
				newString += rules[currentChar];
			}
			else
			{
				newString += currentChar.ToString();
			}
		}
		currentString = newString;
		Debug.Log(currentString);
	}
	
	void DrawChar()
	{
		char[] stringChar = currentString.ToCharArray();
		for (int i = 0; i < stringChar.Length; i++)
		{
			char curChar = stringChar[i];
			if (curChar == 'F')
			{
				// move forward
				Vector3 initPosition = transform.position;
				transform.Translate(Vector3.up * length);
				Debug.DrawLine(initPosition, transform.position, Color.white, 10000.0f, false); //
			}
			else if (curChar == '+') // 회전
			{
				transform.Rotate(new Vector3(Random.Range(-angle, angle), Random.Range(-angle, angle), Random.Range(-angle, angle)));
			}else if (curChar == '-') // 회전
			{
				transform.Rotate(new Vector3(Random.Range(angle, -angle), Random.Range(angle, -angle), Random.Range(angle, -angle)));
			}
			else if (curChar == '[')
			{
				TransformInfo ti = new TransformInfo();
				ti.position = transform.position;
				ti.rotation = transform.rotation;
				transformStack.Push(ti);
			}
			else if (curChar == ']')
			{
				TransformInfo ti = transformStack.Pop();
				transform.position = ti.position;
				transform.rotation = ti.rotation;
			}
		}
		isGenerating = false;
	}
}
