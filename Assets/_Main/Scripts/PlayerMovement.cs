using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

public class PlayerMovement : MonoBehaviour
{

    public Light2D light2d;
    public Collider2D col;


    Vector3 mousePosition;
    [SerializeField] private float moveSpeed;
    Vector2 position = new Vector2(0f,0f);

    Rigidbody2D rb;

    

     [SerializeField] [Range(0, 100)] private float life = 100;

    private AudioSource audioSource;



    private void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        audioSource = rb.GetComponent<AudioSource>();   
       
    }

    private void Update()
    {
        
        mousePosition =Input.mousePosition;
        mousePosition = Camera.main.ScreenToWorldPoint(mousePosition);

        position = Vector2.Lerp(transform.position, mousePosition,moveSpeed);

        Vector2 direction = new Vector2(mousePosition.x - transform.position.x,mousePosition.y - transform.position.y);
        transform.up = direction;

            light2d.intensity = life / 100;

        if (life<=0)
        {
            gameObject.SetActive(false);
            
        }
  
       
    }

    private void FixedUpdate()
    {
        life = life -5 *Time.deltaTime;

        rb.MovePosition(position);

        

    }

  

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.gameObject.tag == "cheese")
        {
            audioSource.Play();

            if(life<=70)
            {
                life = life + 30;
            }
            else 
            {
                life = 100;
            }

            
           

        }
    }
}
