using NUnit.Framework;
using UnityEngine;
using System.Collections.Generic;

public class bezierTestDELETELATER : MonoBehaviour
{
    public List<Vector3> Path = new List<Vector3>();
    public LineRenderer lr;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    private void OnValidate()
    {
        var p = RoundCorners(Path);
        lr.positionCount = p.Count;
        for (int i = 0; i < p.Count; i++)
        {
            lr.SetPosition(i, p[i]);
        }
    }

    private List<Vector3> Bezierize(List<Vector3> path, float stepSize = 0.1f)
    {
        Debug.Log("Bezierize");

        if (path.Count < 2)
            return path;

        List<Vector3> output = new List<Vector3>();

        for (int i = 0; i < path.Count - 3; i++)
        {
            Vector3 a = path[i], b = path[i + 1], c = path[i + 2];

            for (float t = 0; t < 1f; t += stepSize)
            {
                output.Add(Vector3.Lerp(Vector3.Lerp(a, b, t), Vector3.Lerp(b, c, t), t));
            }
        }

        Debug.Log(output.Count);

        return output;
    }

    private List<Vector3> RoundCorners(List<Vector3> path, float stepSize = 0.1f)
    {
        if (path.Count < 2)
            return path;
        Vector3 a, b, c;
        List<Vector3> output = new List<Vector3>();

        output.Add(path[0]);

        for (int i = 1; i < path.Count-1; i++)
        {
            b = path[i];
            a = path[i - 1] + .75f * (b - path[i - 1]);
            c = b + .25f * (path[i + 1] - b);

            for (float t = 0; t < 1f; t += stepSize)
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

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        foreach (var point in Path)
        {
            Gizmos.DrawSphere(point, 0.05f);
        }
        for (int i = 1; i < Path.Count; i++)
        {
            Gizmos.DrawLine(Path[i - 1], Path[i]);
        }
    }
}
