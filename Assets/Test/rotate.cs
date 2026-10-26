using UnityEngine;

public class rotate : MonoBehaviour
{
    [SerializeField] float speed = 10f;

    // Update is called once per frame
    void Update()
    {
        gameObject.transform.eulerAngles += new Vector3(0, speed * Time.deltaTime, 0);
    }
}
