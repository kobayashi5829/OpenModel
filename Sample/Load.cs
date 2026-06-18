using UnityEngine;
using OpenModel;

public class Load : MonoBehaviour
{
    [SerializeField] private string _uuid;
    
    async void Start()
    {

        var model = await ModelLoader.Instantiate(_uuid, Vector3.zero, Quaternion.identity);
        var avater = await ModelLoader.GenerateAvater(_uuid, model);

        var animator = model.AddComponent<Animator>();
        animator.avatar = avater;
    }
}
