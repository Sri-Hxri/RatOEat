using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class Retry : MonoBehaviour
{
    public void retrybutton()
    {

        SceneManager.LoadScene(2);

    }

    public void mainmenubutton()
    {
        SceneManager.LoadScene(0);
    }
}

