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
    private void polishPath(List<Vector3> output, LineRenderer inputLR)
    {
        //applies the movement
        inputLR.positionCount = output.Count;
        inputLR.SetPositions(output.ToArray());
        //polishing step, simplifies the number of points to a cruder curve and then moves them up by the offset
        inputLR.Simplify(PPPStepLength*2); //PPPST*2 to eat most of the steps, without it we end up with thousands of points which either overflows or breaks the rendering
        //do the swooshy thing
        //apply the offset
        Vector3 offset = new Vector3(0, 0.3f, 0);
        for (int i = 0; i < inputLR.positionCount; i++)
        {
            inputLR.SetPosition(i, inputLR.GetPosition(i)+offset);
        }
        
    }
    /*
     * NOTES:
     * im thinking
     * current needs
     * 1. a way to render paths equal to the amount of agents | currently done by giving each player an 
     * 2. a way to attach those paths to the agents easier | can maybe be done sort of easily? either way i should start with just moving teh code in here
     * 3. the linerenderer components for PLR, ALR and ELR need to be replaces with something else
     * the current idea is to make a octagonal tube between each point basically, maybe draw a sphere at each point too or something to fill gaps
     *
     * i think making a new dictionary here could be fine? since it wouldnt hurt to have more rendering components but shrug we'll figure it out
     * for now i just want to make it work in a graybox enviroment, all i really need it to be able to do is like.. not look like ass
     */

    /*
     *Notes 2!!
     * raindrop fix, try to send a beam from above near the issue and then add that corner +- some bullshit
     * normalfix, finds the center between where the two clippoints are and then pushes out from that normal towards terrain
     */

    #region Bezier BS
    private List<Vector3> Bezierize(List<Vector3> path, float stepSize = 0.1f)
    {
        if (path.Count < 2)
            return path;

        List<Vector3> output = new List<Vector3>();

        for (int i = 0; i < path.Count - 3; i++)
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
