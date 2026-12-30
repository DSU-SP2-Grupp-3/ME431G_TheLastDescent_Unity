using System.Collections.Generic;
using UnityEngine;

public class PathRenderer : MonoBehaviour
{
    [SerializeField, Min(0.1f)] private float PPPStepLength;
    //for now i am just going to pass in the visualing from visualizer i think? though since it uses paired linerenderers to agents i think we can solve it in here too?
    //something about
    private LineRenderer PLR; //Preview Line Renderer
    public void DrawPreview(Vector3[] inputCorners) //this one uses its own renderer so it doesnt need to be paired
    {
        PPP(inputCorners, PLR);
    }

    private LineRenderer ALR;
    public void DrawAgentPath(Vector3[] inputCorners, LineRenderer lineRenderer)
    {
        ALR = lineRenderer;
        if (ALR.positionCount == 0)
        {
            PPP(inputCorners, ALR);
        }
        else //append path instead
        {
            int startIndex = ALR.positionCount - 1;
            //todo fix this by adding custom code, currently not acceptable under PPP
            ALR.positionCount += inputCorners.Length - 1;
            for (int i = 0; i < inputCorners.Length; i++)
            {
                ALR.SetPosition(i+startIndex, inputCorners[i]);
            }
        }
    }

    private LineRenderer ELR;
    public void DrawExplorePath(Vector3[] inputCorners, LineRenderer lineRenderer)
    {
        PPP(inputCorners, lineRenderer);
        // ELR = lineRenderer;
        // ELR.positionCount = inputCorners.Length;
        // ELR.SetPositions(inputCorners);
    }
    
    //Raindrop method, sort of inspired by Larian Stuidos AIMesh
    #region RainDropFix
    ///<summary>
    /// the stupidest but also simplest fix where we simply just add a BUNCH more points
    /// the points are created based on the distance between each of the points and then returned back to the player
    /// </summary>
    /// using move towards makes us not be able to overshoot any point but it also introduces some annoyances with the deltasize of that function
    private void PPP(Vector3[] inputCorners, LineRenderer inputLR)
    {
        inputLR.positionCount = 0;
        List<Vector3> output = new List<Vector3>();
        float distance;
        for (int i = 0; i < inputCorners.Length - 1; i++) //for each inputCorner
        {
            output.Add(inputCorners[i]);
            distance = Vector3.Distance(inputCorners[i], inputCorners[i + 1]);
            if (distance > PPPStepLength)
            {
                    for (float j = 0; j < distance/PPPStepLength; j += PPPStepLength) //for the MoveTowards Interpolation
                    {
                        Physics.Raycast(
                            Vector3.MoveTowards(inputCorners[i], inputCorners[i + 1], j)
                                        + new Vector3(0, 10, 0)
                            , Vector3.down
                            , out RaycastHit hit
                            , float.MaxValue
                            , LayerMask.GetMask("Ground")
                            );
                            output.Add(hit.point);
                    }        
            }
        }
        polishPath(output, inputLR);
    }
    #endregion

    [SerializeField, Min(0)] private float SimplifySize;

    private void polishPath(List<Vector3> output, LineRenderer inputLR)
    {
        //do the swooshy thing
        //output = Bezierize(output);
        //applies the movement
        inputLR.positionCount = output.Count;
        inputLR.SetPositions(output.ToArray());
        //polishing step, simplifies the number of points to a cruder curve and then moves them up by the offset
        inputLR.Simplify(SimplifySize); //PPPST*2 to eat most of the steps, without it we end up with thousands of points which either overflows or breaks the rendering
        //apply the offset
        Vector3 offset = new Vector3(0, 0.3f, 0);
        for (int i = 0; i < inputLR.positionCount; i++)
        {
            inputLR.SetPosition(i, inputLR.GetPosition(i)+offset);
        }
        
    }
    
    #region Bezier BS
    private List<Vector3> Bezierize(List<Vector3> path, float stepSize = 0.1f)
    {
        if (path.Count < 2 || stepSize <= 0.001f)
            return path;

        List<Vector3> output = new List<Vector3>();

        for (int i = 0; i < path.Count - 2; i++)
        {
            Vector3 a = path[i], b = path[i+1], c = path[i+2];

            for (float t = 0; t < 1f; t += stepSize)
            {
                output.Add(Vector3.Lerp(Vector3.Lerp(a, b, t), Vector3.Lerp(b, c, t), t));
            }
        }
        return output;
    }
    #endregion
}
