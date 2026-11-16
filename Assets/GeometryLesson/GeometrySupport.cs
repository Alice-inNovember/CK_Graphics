using UnityEngine;

public class GeometrySupport : MonoBehaviour
{
    void Start()
    {
        Debug.Log(Application.unityVersion);
        Debug.Log(SystemInfo.graphicsDeviceType);
        Debug.Log(SystemInfo.supportsGeometryShaders);
        Debug.Log(SystemInfo.graphicsShaderLevel);
    }
}
