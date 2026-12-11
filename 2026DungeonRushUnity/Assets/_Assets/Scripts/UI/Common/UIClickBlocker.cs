using UnityEngine;
using UnityEngine.EventSystems;

// Chặn click nổi lên nút cha (vd nút nền "bấm ra ngoài để đóng"): bấm vào hình có raycast trong khung popup thì không đóng.
public class UIClickBlocker : MonoBehaviour, IPointerClickHandler
{
    public void OnPointerClick(PointerEventData eventData) { }
}
