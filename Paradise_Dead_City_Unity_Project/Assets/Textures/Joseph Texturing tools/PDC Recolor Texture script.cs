
using UnityEngine;

public class PDCRecolorTextureScript : MonoBehaviour
{
    [Header("Material Settings")]
    public Material targetMaterial;

    [Header("Color Settings")]
    public Color newColor = Color.red;

    // Must match the Shader Graph Reference name
    private static readonly int ColorID = Shader.PropertyToID("_New_Color");

    public void Recolor(Color color)
    {
        newColor = color;

        if (targetMaterial != null)
        {
            targetMaterial.SetColor(ColorID, newColor);
        }
        else
        {
            Debug.LogWarning("No target material assigned!");
        }
    }

    
}
