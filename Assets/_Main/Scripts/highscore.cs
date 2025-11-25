using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class highscore : MonoBehaviour
{

    private string hscore;

    [SerializeField] TextMeshProUGUI scoretext;

    // Start is called before the first frame update
    void Start()
    {
      hscore =  PlayerPrefs.GetString("highscore");

        
    }

    // Update is called once per frame
    void Update()
    {
       scoretext.text = hscore;
    }
}
