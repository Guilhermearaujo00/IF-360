using System;
using UnityEngine;

namespace RoleUI
{
    /// <summary>Biblioteca de estilos de falantes para aplicação no diálogo.</summary>
    [CreateAssetMenu(menuName = "RoleUI/Biblioteca de Estilos de Falantes", fileName = "RoleSpeakerStyleLibrary")]
    public class RoleSpeakerStyleLibrary : ScriptableObject
    {
        [Serializable]
        public class Entrada
        {
            public string personagem;
            public Color corEtiqueta = RoleTheme.Green;
        }

        public Entrada[] estilos = Array.Empty<Entrada>();

        /// <summary>Tenta obter a cor da etiqueta para o personagem informado.</summary>
        public bool TentarObterCor(string personagem, out Color cor)
        {
            if (!string.IsNullOrEmpty(personagem) && estilos != null)
            {
                for (int i = 0; i < estilos.Length; i++)
                {
                    var e = estilos[i];
                    if (e != null && string.Equals(e.personagem, personagem, StringComparison.OrdinalIgnoreCase))
                    {
                        cor = e.corEtiqueta;
                        return true;
                    }
                }
            }

            cor = RoleTheme.Green;
            return false;
        }

        /// <summary>Obtém a cor da etiqueta para o personagem, ou a cor padrão se não houver estilo.</summary>
        public Color ObterCor(string personagem, Color corPadrao)
        {
            return TentarObterCor(personagem, out var cor) ? cor : corPadrao;
        }
    }
}
