using UnityEngine;

public class PathRenderer : MonoBehaviour
{
    public LineRenderer PLR; //Preview
    public LineRenderer NLR; //Normal
    //todo consolidate PLR and NLR into one maybe?

    public void DrawPreview(Vector3[] inputCorners)
    {
        PLR.positionCount = inputCorners.Length;
        NLR.SetPositions(inputCorners);
    }

    public void DrawNormal()
    {
        
    }
    
    /*
     * NOTES:
     * im thinking
     */
}
