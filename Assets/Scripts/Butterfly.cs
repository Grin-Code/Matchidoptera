using System.Collections.Generic;
using UnityEngine;

public class Butterfly : MonoBehaviour
{
    public enum ButterflySpecies
    {
        Default = 8,
        Monarch = 0,
        LesserMonarch = 1,
        MeadowArgus = 2,
        four = 3,
        five = 4,
        six = 5,
        seven = 6,
        eight = 7,
    }

    struct FallingState
    {
        public float fromY, toY, duraion, progress;
    }

    public List<GameObject> butterflySpeciesPrefabs;
    Material material;
    public int row;
    public int col;

    public bool matched;
    public bool spawned;
    FallingState falling;
    public ButterflySpecies Species;

    Animator animator;
    bool hovered;
    private void Awake()
    {
        falling.progress = -1;
    }
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        material = GetComponent<Renderer>().material;
        GameObject model = null;

        switch (Species)
        {
            case ButterflySpecies.Monarch: 
                material.color = Color.red;
                model = Instantiate(butterflySpeciesPrefabs[(int)Species], this.transform);
                model.transform.localPosition = new Vector3(0,1,0);
                break;
            case ButterflySpecies.LesserMonarch: 
                material.color = Color.aliceBlue;
                model =Instantiate(butterflySpeciesPrefabs[(int)Species], this.transform);
                model.transform.localPosition = new Vector3(0, 1, 0);
                break; 
            case ButterflySpecies.MeadowArgus: 
                material.color = Color.plum;
                model = Instantiate(butterflySpeciesPrefabs[(int)Species], this.transform);
                model.transform.localPosition = new Vector3(0, 1, 0);
                break;
            case ButterflySpecies.four:material.color = Color.turquoise;
                break;
            case ButterflySpecies.five: material.color = Color.orange;
                break; 
            case ButterflySpecies.six: material.color = Color.burlywood;
                break;
            case ButterflySpecies.seven: material.color = Color.pink;
                break;
            case ButterflySpecies.eight: material.color = Color.rosyBrown;
                break;
            default:
                break;
        }

        if(model != null)
            animator = model.GetComponent<Animator>();

    }

    public void ToggleHover()
    {
        hovered = !hovered;

        animator.SetBool("Hovered", hovered);
    }

    public float Fall(float toY, float speed)
    {
        falling.fromY = this.transform.localPosition.z;
        falling.toY = toY;
       
        falling.duraion = (falling.fromY - toY) / speed;
        falling.progress = 0;
        //enabled = true; 
        return falling.duraion;
    }

    // Update is called once per frame
    void Update()
    {
        if(falling.progress >= 0)
        {
            Vector3 position = transform.localPosition;
            falling.progress += Time.deltaTime;
            if (falling.progress >= falling.duraion)
            {
                falling.progress = -1;
                position.z = falling.toY;
                //enabled
            }
            else
            {
                position.z = Mathf.Lerp(falling.fromY, falling.toY, falling.progress/falling.duraion);
            }
            transform.localPosition = position;
        }
    }
}
