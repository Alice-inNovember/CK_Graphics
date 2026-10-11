using UnityEngine;

public class Matrix : MonoBehaviour
{
	// Start is called once before the first execution of Update after the MonoBehaviour is created
	void Start()
	{
		Matrix4x4 Origin = new Matrix4x4(
			new Vector4(1, 0, 0, 0),
			new Vector4(0, 1, 0, 0),
			new Vector4(0, 0, 1, 0),
			new Vector4(2, 1, 4, 1)
		);
		transform.position = Origin.GetColumn(3);
		Debug.Log(gameObject.transform.position);
		
		Matrix4x4 Move = new Matrix4x4(
			new Vector4(1, 0, 0, 0),
			new Vector4(0, 1, 0, 0),
			new Vector4(0, 0, 1, 0),
			new Vector4(3, 2, 1, 1)
		);

		Vector3 newPosition = Move * gameObject.transform.position;
		gameObject.transform.position = newPosition;
		Debug.Log(gameObject.transform.position);
	}
}
