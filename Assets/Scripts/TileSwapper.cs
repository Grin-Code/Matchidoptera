using UnityEngine;

[System.Serializable]
public class TileSwapper
{
    [SerializeField, Range(0.1f, 10f)]
    float duration = 0.25f;
    [SerializeField, Range(0f, 1f)]
    float maxDepthOffset = 0.5f;

    Butterfly butterflyA, butterflyB;
    Vector3 positionA, positionB;
    float progess = -1f;
    bool pingpong;

    public float Swap(Butterfly a, Butterfly b, bool PingPong)
    {
        butterflyA = a;
        butterflyB = b;
        positionA = a.transform.position;
        positionB = b.transform.position;
        pingpong = PingPong;
        progess = 0;

        return PingPong ? 2f * duration : duration;
    }

    public void Update()
    {
        if(progess < 0f)
        {
            return;
        }       
        progess += Time.deltaTime;
        if(progess >=duration)
        {
            if(pingpong)
            {
                progess -= Time.deltaTime;
                pingpong = false;
                (butterflyA, butterflyB) = (butterflyB, butterflyA);
            }
            else
            {
                progess = -1;
                butterflyA.transform.localPosition = positionB;
                butterflyB.transform.localPosition = positionA;
                return;
            }
        }

        float t = progess / duration;
        float y = Mathf.Sign(Mathf.PI * t) * maxDepthOffset;
        Vector3 p = Vector3.Lerp(positionA, positionB, t);
        p.y= -y;
        butterflyA.transform.localPosition = p;
        p = Vector3.Lerp(positionA, positionB, 1 - t);
        p.y = y;
        butterflyB.transform.localPosition = p;
    }
}