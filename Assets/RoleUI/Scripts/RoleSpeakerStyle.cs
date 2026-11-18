using UnityEngine;

namespace RoleUI
{
    /// <summary>Estilo visual de um personagem/falante (cor de etiqueta, etc.).</summary>
    [CreateAssetMenu(menuName = "RoleUI/Estilo de Falante", fileName = "RoleSpeakerStyle")]
    public class RoleSpeakerStyle : ScriptableObject
    {
        [Tooltip("Nome do personagem/falante (comparação usada na biblioteca).")]
        public string personagem;

        [Tooltip("Cor da etiqueta do falante no diálogo.")]
        public Color corEtiqueta = RoleTheme.Green;
    }
}
