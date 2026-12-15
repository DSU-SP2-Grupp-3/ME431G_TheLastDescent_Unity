using UnityEngine;

public class PathRenderer : MonoBehaviour
{
    //todo consolidate PLR and NLR into one maybe?

    //for now i am just going to pass in the visualing from visualizer i think? though since it uses paired linerenderers to agents i think we can solve it in here too?
    //something about
    private LineRenderer PLR; //Preview Line Renderer
    public void DrawPreview(Vector3[] inputCorners) //this one uses its own renderer so it doesnt need to be paired
    {
        PLR.positionCount = inputCorners.Length;
        PLR.SetPositions(inputCorners);
    }

    private LineRenderer ALR;
    public void DrawAgentPath(Vector3[] inputCorners, LineRenderer lineRenderer)
    {
        ALR = lineRenderer;
        if (ALR.positionCount == 0)
        {
            ALR.positionCount = inputCorners.Length;
            ALR.SetPositions(inputCorners);
        }
        else //append path instead
        {
            int startIndex = ALR.positionCount - 1;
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
        ELR = lineRenderer;
        ELR.positionCount = inputCorners.Length;
        ELR.SetPositions(inputCorners);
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
}
