using System;
using System.Collections.Generic;
using TMPro;
using Unity.Mathematics;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;
using static Butterfly;

public class GridManager : MonoBehaviour
{

    public float GridSize = 36;
    int rc;
    public GameObject butterflyPrefab;

    Butterfly[,] grid;
    readonly float gridOffsetX = 0f;
    readonly float gridOffsetY = .5f;
    readonly float SpacingX = 5.75f;
    readonly float SpacingY = 3.25f;

    [SerializeField, Range(0.1f, 1f)]
    float dragThreshold = .5f;

    LayerMask mask;

    public InputActionAsset gameplayActions;

    public bool Dragable = false;

    List<Match> matches;
    public bool HasMatches => matches.Count > 0;

    public List<int2> clearedButterflys;

    bool needsFilling;

    public List<DropTiles> dropTiles;

    public ButterflySpecies matchingSpecies;

    [SerializeField]
    TileSwapper tileSwapper;
    float busyDuration;
    public bool isBusy => busyDuration > 0f;

    [SerializeField, Range(0.1f, 20)]
    float dropSpeed = 8f;
    [SerializeField, Range(0, 10)]
    float newDropOffset = 2;

    public float matchedWonders;
    public float matchedLesserWonders;
    public float matchedMellowArgus;
    public float TargetWonders = 20;
    public float TargetLesserWonders = 32;
    public float TargetMellowArgus = 8;

    public TextMeshProUGUI wondersText;
    public TextMeshProUGUI lesserWonderText;
    public TextMeshProUGUI mellowArgusText;

    public PauseMenu UI;

    private void Awake()
    {
        gameplayActions.FindActionMap("Player").FindAction("Attack").performed += HandleInputClick;
    }
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        mask = LayerMask.GetMask("Butterfly");
        rc = (int)Mathf.Sqrt(GridSize);
        grid = new Butterfly[rc, rc];
        matches = new();
        clearedButterflys = new();
        dropTiles = new();
        busyDuration = 0f;
        for (int r = 0; r < rc - 1; r++)
        {
            for (int c = 0; c < rc - 1; c++)
            {
                grid[r, c] = GenerateButterfly(r, c);
            }
        }
    }

    Butterfly GenerateButterfly(int r,int c)
    {
        Butterfly butterfly = Instantiate(butterflyPrefab).GetComponent<Butterfly>();
        butterfly.Species = GetRandomspecies();
        butterfly.row = r;
        butterfly.col = c;
        butterfly.transform.parent = this.transform;
        butterfly.transform.position = new Vector3((r + gridOffsetX) * SpacingX, 0, (c + gridOffsetY) * SpacingY);

       return butterfly;
    }

    // Update is called once per frame
    void Update()
    {
        if(Dragable)
            HandleInputDrag();
            
        DoWork();

        HoverTiles();
    }

    void DoWork()
    {
        if(busyDuration > 0f)
        {
            tileSwapper.Update();
            busyDuration -= Time.deltaTime;
            if (busyDuration > 0f)
                return;
        }
        if (HasMatches)
            ProcessCleared();
        else if (needsFilling)
            DropedTiles();
    }

    Butterfly hovered;
    void HoverTiles()
    {
        Ray ray = Camera.main.ScreenPointToRay(Mouse.current.position.ReadValue());
        if (Physics.Raycast(ray, out RaycastHit hit, 100, mask))
        {
            Transform hitObject = hit.transform;
            if( hovered != null && hovered.transform != hit.transform)
            {
                hovered.ToggleHover();
            }
            hovered = hitObject.GetComponent<Butterfly>();
            hovered.ToggleHover();

        }
    }

    static readonly (ButterflySpecies species, float weight)[] s_ButterflySpeciesWeights =
    {
        (ButterflySpecies.Monarch, 0.3334f),
        (ButterflySpecies.LesserMonarch, 0.3334f),
        (ButterflySpecies.MeadowArgus, 0.3334f),
    };

    static ButterflySpecies GetRandomspecies()
    {
        float total = 0f;
        foreach (var w in s_ButterflySpeciesWeights)
            total += w.weight;

        float r = UnityEngine.Random.value * total;

        foreach (var w in s_ButterflySpeciesWeights)
        {
            if (r < w.weight)
                return w.species;
            r -= w.weight;
        }

        return s_ButterflySpeciesWeights[^1].species;
    }
    
    public Vector3 dragStart;

    bool isDragging;

    void HandleInputDrag()
    {
        if (!isDragging && Mouse.current.leftButton.IsPressed())
        {
            dragStart = Mouse.current.position.ReadValue();
            isDragging = true;
        }
        else if (isDragging && Mouse.current.leftButton.IsPressed())
        {
            isDragging = EvaluateDrag(dragStart, Mouse.current.position.ReadValue());
        }
        else
        {
            isDragging = false;
        }
    }

    void HandleInputClick(InputAction.CallbackContext context)
    {
        if(dragStart == Vector3.zero)
        {
            dragStart = Mouse.current.position.ReadValue();
        }
        else
        {
            if (!EvaluateDrag(dragStart, Mouse.current.position.ReadValue()))
                dragStart = Vector3.zero;
        }    
    }

    float2 ScreenToGrid(Vector3 screenPosition, bool start = false)
    {
        Ray ray = Camera.main.ScreenPointToRay(screenPosition);
        if (Physics.Raycast(ray, out RaycastHit hit, 100, mask))
        {
            Transform hitObject = hit.transform;
            if (start)
                matchingSpecies = hitObject.GetComponent<Butterfly>().Species;

            return new float2(hitObject.transform.position.x/SpacingX, hitObject.transform.position.z / SpacingY);
        }
        return -1;
    }

    public bool EvaluateDrag(Vector3 start, Vector3 end)
    {
        float2 a = ScreenToGrid(start, true), b = ScreenToGrid(end);
        var move = new Move(
            (int2)a, (b - a) switch
            {
                var d when d.x > dragThreshold => MoveDirection.Right,
                var d when d.x < -dragThreshold => MoveDirection.Left,
                var d when d.y > dragThreshold => MoveDirection.Up,
                var d when d.y < -dragThreshold => MoveDirection.Down,
                _ => MoveDirection.None
            }
        );

        if (move.IsValid && a.x != -1 && b.x != -1)
        {
            DoMove(move);
            return false;
        }
        return true;
    }

    void DoMove(Move move)
    {
        bool success = TryMove(move);
        Butterfly a = grid[move.From.x, move.From.y], b = grid[move.To.x, move.To.y];
        busyDuration = tileSwapper.Swap(a, b, !success);
        if (success)
        {
            grid[move.From.x, move.From.y].transform.position = b.transform.position;
            grid[move.To.x, move.To.y].transform.position = b.transform.position;
        }
    }

    public bool TryMove(Move move)
    {
        Swap(move.From, move.To);
        if (FindMatches())
        {
            return true;
        }
        Swap(move.From, move.To);
        return false;
    }

    void Swap(int2 a, int2 b) => (grid[a.x, a.y], grid[b.x, b.y]) = (grid[b.x, b.y], grid[a.x, a.y]);



    bool FindMatches()
    {
        for (int y = 0; y < rc - 1; y++) 
        {
            Butterfly start = grid[0, y];
            int length = 1;
            for (int x = 1; x < rc - 1; x++) 
            {
                Butterfly t = grid[x, y];
                if (t.Species == start.Species)
                    length++;
                else
                {
                    if (length >= 3)
                    {
                        matches.Add(new Match(x - length, y, length, true));
                    }
                    start = t;
                    length = 1;
                }
            }
            if(length >=3)
            {
                matches.Add(new Match(rc - length, y, length, true));
            }
        }

        for (int x = 0; x < rc -1; x++)
        {
            Butterfly start = grid[x, 0];
            int length = 1;
            for (int y = 1; y < rc - 1; y++)
            {
                Butterfly t = grid[x, y];
                if (t.Species == start.Species)
                    length++;
                else
                {
                    if (length >= 3)
                    {
                        matches.Add(new Match(x, y - length, length, false));
                    }
                    start = t;
                    length = 1;
                }
            }
            if (length >= 3)
            {
                matches.Add(new Match(x, rc - length, length, false));
            }
        }

        return HasMatches;
    }

    void ProcessCleared() 
    {
        ProcessMatches();

        for (int i = 0; i < clearedButterflys.Count; i++)
        {
            int2 c = clearedButterflys[i];
            Butterfly cleared = grid[c.x, c.y];
            switch(cleared.Species)
            {
                case ButterflySpecies.Monarch:
                    matchedWonders++;
                    wondersText.text = $"{matchedWonders} / {TargetWonders} Wanderers";
                    break;
                case ButterflySpecies.LesserMonarch:
                    matchedLesserWonders++;
                    lesserWonderText.text = $"{matchedLesserWonders} / {TargetLesserWonders} Lesser Wonders";
                    break;
                case ButterflySpecies.MeadowArgus:
                    matchedMellowArgus++;
                    mellowArgusText.text = $"{matchedMellowArgus} / {TargetMellowArgus} Mellow Argus";
                    break;
            }
            Destroy(cleared.gameObject);
            //grid[c.x, c.y].Despawn();
            grid[c.x, c.y] = null;
            if(matchedLesserWonders >= TargetLesserWonders && matchedWonders >= TargetWonders && matchedMellowArgus >= TargetWonders)
            {
                UI.Win();
            }
        }
    }

    void ProcessMatches()
    {
        clearedButterflys.Clear();
        foreach (Match match in matches)
        {
            int2 step = match.isHorizontal ? new int2(1, 0) : new int2(0, 1);
            int2 c = match.coordinates;
            for (int i =0; i < match.length; c += step, i++)
            {   
                if (grid[c.x, c.y]  != null&& grid[c.x, c.y].matched != true)
                {
                    grid[c.x, c.y].matched = true;
                    clearedButterflys.Add(new int2(c.x, c.y));
                }
            }
        }

        matches.Clear();
        needsFilling = true;
    }

    void DropedTiles()
    {
        DropTiles();

        for(int i =0; i < dropTiles.Count; i++)
        {
            DropTiles dropped = dropTiles[i];
            Butterfly butterfly;
            if(dropped.fromY < rc - 1)
            {
                butterfly = grid[dropped.coords.x, dropped.fromY];
            }
            else
            {
                butterfly = GenerateButterfly(dropped.coords.x, dropped.fromY);
                butterfly.spawned = true;
            }
            grid[dropped.coords.x, dropped.coords.y] = butterfly;
            busyDuration = Mathf.Max(
                butterfly.Fall((dropped.coords.y + gridOffsetY) * SpacingY, dropSpeed), busyDuration
            );
        }
        needsFilling = false;
        FindMatches();
    }

    void DropTiles()
    {
        dropTiles.Clear();
        for (int x = 0; x < rc - 1; x++) 
        {
            int holeCount = 0;
            for (int y = 0; y < rc - 1; y++) 
            {                
                if (grid[x, y] == null)
                    holeCount++;
                else if (holeCount > 0) 
                {
                    dropTiles.Add(new DropTiles(x, y - holeCount, holeCount));
                }
            }
            for (int h = 1; h <= holeCount; h++)
            {
                dropTiles.Add(new DropTiles(x, (rc-1) - h, holeCount));
            }   
        }
    }



}

public enum MoveDirection
{
    None, Up, Right, Down, Left
}