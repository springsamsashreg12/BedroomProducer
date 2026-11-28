using UnityEngine;

public class PuskToggle : MonoBehaviour
{
    public void OpenClose(GameObject menu)
    {
        menu.SetActive(!menu.activeSelf);
    }
}
