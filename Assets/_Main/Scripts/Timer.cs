using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using UnityEngine.Rendering.Universal;

public class Timer : MonoBehaviour
{

    public Light2D Light;

    public string highscore;

    [SerializeField] TextMeshProUGUI timertext;
    float timeelapsed;

    private float newtime;


    public string curentscore;

    public GameObject rety;
    public GameObject mM;

    private void Start()
    {
        PlayerPrefs.SetFloat("currentscore", 0);
        
    }
    // Update is called once per frame
    void Update()
    {
        
        int minutes =Mathf.FloorToInt(timeelapsed / 60);
        int seconds =Mathf.FloorToInt(timeelapsed % 60);

        timertext.text = string.Format("{0:00}:{1:00}",minutes,seconds) ;


        if (Light.intensity >= 0)
        {
            timeelapsed += Time.deltaTime;
            rety.SetActive(false);
            mM.SetActive(false);
        }
        else
        {
            timeelapsed = timeelapsed + 0;
            curentscore = timertext.text;

            rety.SetActive(true);
            mM.SetActive(true); 
          
        }

        if(timeelapsed > newtime)
        {

            PlayerPrefs.SetString("highscore", curentscore);
        }
    }
}
