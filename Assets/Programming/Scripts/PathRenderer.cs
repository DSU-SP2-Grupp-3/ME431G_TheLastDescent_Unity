using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

public class PathRenderer : MonoBehaviour
{
    [SerializeField, Min(0.1f)] private float PPPStepLength;
    //for now i am just going to pass in the visualing from visualizer i think? though since it uses paired linerenderers to agents i think we can solve it in here too?
    //something about
    private LineRenderer PLR; //Preview Line Renderer

    
    public void DrawPreview(Vector3[] inputCorners) //this one uses its own renderer so it doesnt need to be paired
    {
        if (PLR.GetPosition(PLR.positionCount - 1) != inputCorners[^1]) { PPP(inputCorners, PLR); }
    }

    public void DrawAgentPath(Vector3[] inputCorners, LineRenderer lineRenderer)
    {
        if (lineRenderer.positionCount == 0)
        {
            PPP(inputCorners, lineRenderer);
        }
        else //append path instead
        {
            int startIndex = lineRenderer.positionCount - 1;
            //todo fix this by adding custom code, currently not acceptable under PPP
            lineRenderer.positionCount += inputCorners.Length - 1;
            for (int i = 0; i < inputCorners.Length; i++)
            {
                lineRenderer.SetPosition(i+startIndex, inputCorners[i]);
            }
        }
    }

    public void DrawExplorePath(Vector3[] inputCorners, LineRenderer lineRenderer)
    {
        if (lineRenderer.positionCount <= 2 
            || lineRenderer.GetPosition(lineRenderer.positionCount - 1) == inputCorners[^1]
            && lineRenderer.GetPosition(0) != inputCorners[0])
        { PPP(inputCorners, lineRenderer); }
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
        //output = RoundCorners(output);
        inputLR.positionCount = output.Count;
        inputLR.SetPositions(output.ToArray());
        inputLR.Simplify(0.08f);
        for (int i = 0; i < inputLR.positionCount - 1; i++)
        {
            output[i] = inputLR.GetPosition(i);
        }
        Vector3[] LRPath = new Vector3[inputLR.positionCount];

        inputLR.GetPositions(LRPath);

        List<Vector3> updatedpath = RoundCorners(LRPath);

        inputLR.positionCount = updatedpath.Count;
        inputLR.SetPositions(updatedpath.ToArray());
        
        //applies the movement
        
        //inputLR.SetPositions(output.ToArray());
        //polishing step, simplifies the number of points to a cruder curve and then moves them up by the offset
        //inputLR.Simplify(SimplifySize); //PPPST*2 to eat most of the steps, without it we end up with thousands of points which either overflows or breaks the rendering
        //inputLR.SetPositions(RoundCorners(inputLR.GetPositions()).ToArray())
        //apply the offset
        Vector3 offset = new Vector3(0, 1f, 0);
        for (int i = 0; i < inputLR.positionCount; i++)
        {
            inputLR.SetPosition(i, inputLR.GetPosition(i)+offset);
        }
        
    }

    #region Bezier BS
    /*private List<Vector3> RoundCorners(List<Vector3> path, float stepSize = 0.1f, float cornerSharpness = .25f)
    {
        if (path.Count < 2)
            return path;
        Vector3 a, b, c;
        List<Vector3> output = new List<Vector3>();

        output.Add(path[0]);

        for (int i = 1; i < path.Count - 1; i++)
        {
            b = path[i];
            a = path[i - 1] + (1-cornerSharpness) * (b - path[i - 1]);
            c = b + (cornerSharpness) * (path[i + 1] - b);

            for (float t = 0; t <= 1f; t += stepSize)
            {
                output.Add(Vector3.Lerp(Vector3.Lerp(a, b, t), Vector3.Lerp(b, c, t), t));
            }
            //a = the 75% mark between previous point in list and this one
            //
            //c = the 25% mark between next point and this one

            ///add A to the list
            ///do the bezier shenannigans
            ///by the end, c is on top of the list by default
        }

        output.Add(path[path.Count - 1]);

        return output;
    }*/

    /// <summary>
    /// Rounds off corners by making them bezier curves
    /// </summary>
    /// <param name="input">The set of points to smooth out</param>
    /// <param name="stepSize">Step size for the bezier. Smaller number means more points and smoother look</param>
    /// <param name="cornerSharpness">How far from a corner to start smoothing. Smaller number => sharper corner.</param>
    /// <param name="lengthTolerance">How short a line needs to be before we don't even bother with it</param>
    /// <returns>A list of points with extra ones in the corners to round it out</returns>
    private List<Vector3> RoundCorners(Vector3[] input, float stepSize = 0.1f, float cornerSharpness = .25f, float lengthTolerance = 0.1f)
    {
        List<Vector3> path = new List<Vector3>();

        for (int i = 0; i < input.Length; i++)
            path.Add(input[i]);

        if (path.Count < 2)
            return path;
        Vector3 a, b, c;
        List<Vector3> output = new List<Vector3>();

        output.Add(path[0]);

        for (int i = 1; i < path.Count - 1; i++)
        {
            if (Vector3.Distance(path[i - 1], path[i]) < lengthTolerance || Vector3.Distance(path[i + 1], path[i]) < lengthTolerance)
                continue;

            b = path[i];
            a = path[i - 1] + (1 - cornerSharpness) * (b - path[i - 1]);
            c = b + (cornerSharpness) * (path[i + 1] - b);

            for (float t = 0; t <= 1f; t += stepSize)
            {
                output.Add(Vector3.Lerp(Vector3.Lerp(a, b, t), Vector3.Lerp(b, c, t), t));
            }
            //a = the 75% mark between previous point in list and this one
            //
            //c = the 25% mark between next point and this one

            ///add A to the list
            ///do the bezier shenannigans
            ///by the end, c is on top of the list by default
        }

        output.Add(path[path.Count - 1]);

        return output;
    }

    #endregion
}
