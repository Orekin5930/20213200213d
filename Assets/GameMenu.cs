using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
 
public class GameMenu : MonoBehaviour
{
    public GameObject menu;            // Menu 판
    public Slider volumeSlider;        // 소리 크기
    public Slider lookSlider;          // 마우스 감도
    public FirstPersonMover mover;     // Player

private void Start()
    {
        menu.SetActive(false);
        volumeSlider.value = AudioListener.volume;     // 게임 전체의 소리 크기
        lookSlider.value = PlayerPrefs.GetFloat("look", mover.lookSpeed);
        mover.lookSpeed = lookSlider.value;
    }
 
    private void Update()
    {
        Keyboard key = Keyboard.current;
        if (key.tabKey.wasPressedThisFrame || key.escapeKey.wasPressedThisFrame) Show(!menu.activeSelf);
        if (!menu.activeSelf) return;
        AudioListener.volume = volumeSlider.value;
        mover.lookSpeed = lookSlider.value;
    }
   
 public void Close()
    {   Show(false);   }
 
    private void Show(bool open)
    {
        menu.SetActive(open);
        mover.canMove = !open;
        Cursor.lockState = open ? CursorLockMode.None : CursorLockMode.Locked;
        if (!open) PlayerPrefs.SetFloat("look", lookSlider.value);
    }
}

