using System;
using UnityEngine;

namespace RoleUI
{
    /// <summary>Eventos estáticos do kit RoleUI para integração de áudio/feedback sem acoplamento.</summary>
    public static class RoleUIEvents
    {
        public static event Action AoNavegar;
        public static event Action AoConfirmar;
        public static event Action AoCancelar;
        public static event Action AoErrar;
        public static event Action AoAcertar;
        public static event Action AoDigitar;
        public static event Action AoAbrir;
        public static event Action AoFechar;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetarEstaticos()
        {
            AoNavegar = null;
            AoConfirmar = null;
            AoCancelar = null;
            AoErrar = null;
            AoAcertar = null;
            AoDigitar = null;
            AoAbrir = null;
            AoFechar = null;
        }

        public static void DispararNavegar() => AoNavegar?.Invoke();
        public static void DispararConfirmar() => AoConfirmar?.Invoke();
        public static void DispararCancelar() => AoCancelar?.Invoke();
        public static void DispararErrar() => AoErrar?.Invoke();
        public static void DispararAcertar() => AoAcertar?.Invoke();
        public static void DispararDigitar() => AoDigitar?.Invoke();
        public static void DispararAbrir() => AoAbrir?.Invoke();
        public static void DispararFechar() => AoFechar?.Invoke();
    }
}
