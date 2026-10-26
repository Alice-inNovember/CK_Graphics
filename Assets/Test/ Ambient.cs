using System;
using UnityEngine;
using UnityEngine.Rendering;

public class  Ambient : MonoBehaviour
{
    [SerializeField] private Color AmbientColor = new Vector4();
	private static readonly int AmbientColorID = Shader.PropertyToID("_ManualLightAmbientColor");


    void Update( )
    {
        Shader.SetGlobalVector(AmbientColorID, AmbientColor);
    }
}
