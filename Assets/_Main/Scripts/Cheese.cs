using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public class Cheese : MonoBehaviour
{

    private Collider2D col;
    
    public List<Transform> cheesespawnlist;

    // Start is called before the first frame update
    void Start()
    {

        col = GetComponent<Collider2D>();
       
    }

    // Update is called once per frame
    void Update()
    {

    }


    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.gameObject.tag == "player")
        {
            Transform chosenLevelPart = cheesespawnlist[Random.Range(0, cheesespawnlist.Count)];

            transform.position = chosenLevelPart.position;
        }
    }
}


