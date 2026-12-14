using Game.Features.Interaction;
using UnityEngine;

public class TestInteractObject : MonoBehaviour, IInteractable
{
    [SerializeField] private string _prompt = "Взаимодействовать";
    [SerializeField] private bool _canInteract = true;
    [SerializeField] private Transform _promptAnchor;

    public string InteractionPrompt => _prompt;
    public bool CanInteract(GameObject interactor) => _canInteract;

    public Vector3 PromptWorldPosition
    {
        get
        {
            if (_promptAnchor != null)
                return _promptAnchor.position;

            if (TryGetComponent(out Collider col))
                return new Vector3(col.bounds.center.x, col.bounds.max.y, col.bounds.center.z);

            return transform.position + Vector3.up;
        }
    }

    public void Interact(GameObject interactor)
    {
        Debug.Log($"{interactor.name} взаимодействует с {name}");
    }
}
