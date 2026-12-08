using UnityEngine;
using UnityEngine.EventSystems;

namespace VampireHunter.Crypt
{
    public struct CryptInputFrame
    {
        public Vector2 Move,Pointer;
        public bool Click,Burst,Potion,Regenerate,Absorb,Dodge,Escape,PointerOverUI;
        public bool Sprint,Guard,Combo,Equip,Interact,Tab,Lock,Recenter,Inspect;
        public Vector2 Look;
        public float Wheel;
        public static CryptInputFrame Read()
        {
            return new CryptInputFrame
            {
                Move=new Vector2(Input.GetAxisRaw("Horizontal"),Input.GetAxisRaw("Vertical")),Pointer=Input.mousePosition,
                Click=Input.GetMouseButtonDown(0),Burst=Input.GetKeyDown(KeyCode.Q),Potion=Input.GetKeyDown(KeyCode.Alpha1),
                Regenerate=Input.GetKeyDown(KeyCode.Alpha2),Absorb=Input.GetKey(KeyCode.E),Dodge=Input.GetKeyDown(KeyCode.Space),Escape=Input.GetKeyDown(KeyCode.Escape),
                Sprint=Input.GetKey(KeyCode.LeftShift),Guard=Input.GetMouseButton(1),Combo=Input.GetKeyDown(KeyCode.R),Equip=Input.GetKeyDown(KeyCode.F),
                Interact=Input.GetKeyDown(KeyCode.E),Tab=Input.GetKeyDown(KeyCode.Tab),Lock=Input.GetMouseButtonDown(2),Recenter=Input.GetKeyDown(KeyCode.V),
                Look=new Vector2(Input.GetAxis("Mouse X"),Input.GetAxis("Mouse Y")),Wheel=Input.mouseScrollDelta.y,
                Inspect=Input.GetKeyDown(KeyCode.F8),
                PointerOverUI=EventSystem.current!=null && EventSystem.current.IsPointerOverGameObject()
            };
        }
    }
}
