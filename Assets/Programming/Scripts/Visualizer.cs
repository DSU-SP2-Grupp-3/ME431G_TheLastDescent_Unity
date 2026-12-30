using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using Unity.Collections;
using UnityEngine;
using UnityEngine.AI;

public class Visualizer : MonoBehaviour
{
    
    #region Variables
    [SerializeField]
    private LineRenderer lineRendererPrefab;
    private LineRenderer previewLineRenderer;

    [SerializeField]
    private TMP_Text packageInfoDisplay, hintDisplay;

    private Dictionary<WorldAgent, VisualizeTools> agentVisualizeTools;
    private Dictionary<WorldAgent, Command> currentlyExecutingCommands;

    [SerializeField]
    private AgentManager agentManager;
    private Locator<ModeSwitcher> modeSwitcher;
    private Locator<TurnManager> turnManager;

    private HashSet<WorldAgent> highlightedAgents;

    [SerializeField]
    private ResourceManager resourceManager;

    [SerializeField]
    private SettingsStorage storedSettings;
#endregion
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    #region notPathRendering

    public PathRenderer pathRend;
    void Awake()
    {
        agentManager.AgentRegistered += OnAgentRegistered;
        agentManager.PreviewUpdated += OnPreviewUpdated;
        agentVisualizeTools = new();
        currentlyExecutingCommands = new();
        highlightedAgents = new();
        previewLineRenderer = Instantiate(lineRendererPrefab, transform);
        previewLineRenderer.name = "previewLineRenderer";
        modeSwitcher = new();
        turnManager = new();
    }

    private void Update()
    {
        // todo: tweak here so we can choose what agents to visualize and when

        foreach (Command command in currentlyExecutingCommands.Values)
        {
            if (command is MoveCommand)
                continue;

            command.VisualizeExecution(this);
        }
    }

    private void OnAgentRegistered(WorldAgent registeredAgent)
    {
        if (registeredAgent.team == WorldAgent.Team.Player)
        {
            LineRenderer queueLineRenderer = Instantiate(lineRendererPrefab, transform);
            queueLineRenderer.name = $"{registeredAgent.name}_queueLineRenderer";
            LineRenderer executionLineRenderer = Instantiate(lineRendererPrefab, transform);
            executionLineRenderer.name = $"{registeredAgent.name}_executionLineRenderer";
            VisualizeTools tools = new(queueLineRenderer, executionLineRenderer);
            agentVisualizeTools.Add(registeredAgent, tools);
            registeredAgent.CommandQueueUpdated += OnCommandQueueUpdated;
        }
    }

    private void OnCommandQueueUpdated(WorldAgent agent, Queue<Command> commandQueue, Command currentlyExecuting)
    {
        /// Consider:
        /// We put the rendering right here in this command
        /// Just have PathRenderer.Render()
        /// It's sent once when you click, Continuously when you hold, and once again when you reach your destination
        /// The actual holy grail
        

        agentVisualizeTools[agent].Reset();
        foreach (Command command in commandQueue)
        {
            command.VisualizeInQueue(this);

            if (command is MoveCommand)
            {
                command.VisualizeInQueue(this);
            }
        }

        if (currentlyExecuting != null)
        {
            currentlyExecutingCommands.TryAdd(agent, currentlyExecuting);
        }
        else
        {
            currentlyExecutingCommands.Remove(agent);
            agentVisualizeTools[agent].StoppedExecuting();
        }
    }

    private void OnPreviewUpdated(CommandManager.CommandPackage commandPackage)
    {
        // reset prefabs
        previewLineRenderer.positionCount = 0;
        packageInfoDisplay.color = Color.white;
        packageInfoDisplay.rectTransform.anchoredPosition = Vector2.zero;

        // calculate bools
        bool enoughResouces = resourceManager.CanQueuePackage(commandPackage);
        bool realTime = modeSwitcher.Get().mode == RoundClock.ProgressMode.Automatic;
        bool canQueue = commandPackage.CanQueueCommands() || realTime;
        float packageApCost = commandPackage.TotalPackageCommandCost();
        float packageResourceCost = resourceManager.TotalCommandCollectionResourceCost(commandPackage.commands);

        // show package cursor
        CursorInfo cInfo = commandPackage.cursorInfo;
        if (cInfo) Cursor.SetCursor(cInfo.texture, cInfo.hotSpot, cInfo.cursorMode);
        else Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);
        packageInfoDisplay.text = "";

        if (commandPackage.hint != null)
        {
            hintDisplay.gameObject.SetActive(true);
            hintDisplay.text = commandPackage.hint;
        }
        else
        { 
            hintDisplay.text = "";
            hintDisplay.gameObject.SetActive(false);
        }

        if (turnManager.Get().executingTurn) return;

        HighlightAgents(commandPackage.highlights, realTime);

        if (!canQueue || !enoughResouces) packageInfoDisplay.color = Color.red;

        // set package info
        packageInfoDisplay.text = "";
        packageInfoDisplay.rectTransform.anchoredPosition = Input.mousePosition;

        if (commandPackage.info is not null and not "") packageInfoDisplay.text += $"{commandPackage.info}\n";
        if (packageApCost > 0f && !realTime) packageInfoDisplay.text += $"{packageApCost:0.0} AP\n";
        if (packageResourceCost > 0f) packageInfoDisplay.text += $"{packageResourceCost:0} Res";

        if (commandPackage.empty) return;

        if ((realTime || commandPackage.clickOnAgentOnly) && commandPackage.type != "click") return;

        foreach (Command command in commandPackage.commands)
        {
            command.VisualizePreview(this);
        }
    }

    private void HighlightAgents(Dictionary<WorldAgent, bool> toHighlight, bool realtime)
    {
        foreach (WorldAgent highlightedAgent in highlightedAgents)
        {
            highlightedAgent.Dehighlight();
        }
        highlightedAgents.Clear();
        foreach (KeyValuePair<WorldAgent, bool> pair in toHighlight)
        {
            if (!realtime || pair.Value) pair.Key.Highlight();
        }
        highlightedAgents.UnionWith(toHighlight.Keys);
    }
#endregion
    public void AppendQueuedPath(NavMeshPath inputPath, WorldAgent agent)
    {
        pathRend.DrawAgentPath(inputPath.corners, agentVisualizeTools[agent].queueLineRenderer);
        // old
        // LineRenderer agentLineRenderer = agentVisualizeTools[agent].queueLineRenderer;
        // if (agentLineRenderer.positionCount == 0) //slips in the path from the agent if there is no path currently
        // {
        //     agentLineRenderer.positionCount = inputPath.corners.Length;
        //     for (int i = 0; i < agentLineRenderer.positionCount; i++) { agentLineRenderer.SetPosition(i, inputPath.corners[i]); }
        // }
        // else // if the rendered path is full it instead appends the input path to line renderer
        // {
        //     int startIndex = agentLineRenderer.positionCount - 1;
        //     agentLineRenderer.positionCount += inputPath.corners.Length - 1;
        //     for (int i = 0; i < inputPath.corners.Length; i++) { agentLineRenderer.SetPosition(i + startIndex, inputPath.corners[i]); }
        // }
    }

    public void DrawPreviewPath(NavMeshPath previewPath) //used during combat to show the potential next path when you have already clicked once.
    {
        pathRend.DrawPreview(previewPath.corners);
        //old code
        //previewLineRenderer.positionCount = previewPath.corners.Length;
        //previewLineRenderer.SetPositions(previewPath.corners);
    }

    public void DrawExecutingPath(NavMeshPath executingPath, WorldAgent agent) //used in exploration mode
    {
        // ideally the drawn path only constists of one line renderer but it was too hard to make work right now -se
        // todo: connect the line rendering later
        
        pathRend.DrawExplorePath(executingPath.corners, agentVisualizeTools[agent].executionLineRenderer);
        
        //oldcode
        // LineRenderer executionLineRenderer = agentVisualizeTools[agent].executionLineRenderer; //ohhhh i see now why this is stupid. we will need a renderer per agent in some way
        // executionLineRenderer.positionCount = executingPath.corners.Length;
        // executionLineRenderer.SetPositions(executingPath.corners);
    }

    private class VisualizeTools
    {
        public LineRenderer queueLineRenderer;
        public LineRenderer executionLineRenderer;

        public VisualizeTools(LineRenderer queueLineRenderer, LineRenderer executionLineRenderer)
        {
            this.queueLineRenderer = queueLineRenderer;
            this.executionLineRenderer = executionLineRenderer;
        }

        public void StoppedExecuting()
        {
            executionLineRenderer.positionCount = 0;
        }

        public void Reset()
        {
            executionLineRenderer.positionCount = 0;
            //queueLineRenderer.positionCount = 0;
        }
    }
}