using UnityEngine;

namespace Game.Features.Interaction
{
    public interface IInteractable
    {
        string InteractionPrompt { get; }
        Vector3 PromptWorldPosition { get; }
        bool CanInteract(GameObject interactor);
        void Interact(GameObject interactor);
    }
}
