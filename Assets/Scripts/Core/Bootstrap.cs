// Assets/Scripts/Core/Bootstrap.cs
using UnityEngine;
using UnityEngine.SceneManagement;

public class Bootstrap : MonoBehaviour
{
    [SerializeField] private string firstScene = "SampleScene";

    private void Start()
    {
        SceneManager.LoadScene(firstScene, LoadSceneMode.Additive);
    }
}