using UnityEngine;

/// <summary>
/// 标记常驻对象：切场景时不卸载。
/// 只能在运行时调用 DontDestroyOnLoad，所以由它在 Awake 里处理。
/// </summary>
[DisallowMultipleComponent]
public class PersistentObject : MonoBehaviour
{
    void Awake()
    {
        DontDestroyOnLoad(gameObject);
    }
}
