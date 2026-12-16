using System;
using static HubeSoft.BitLockerContainer.Texte;

namespace HubeSoft.BitLockerContainer
{
    /// <summary>
    /// Fehler mit einer verständlichen Meldung für den Benutzer. Der Text entsteht erst beim Lesen aus
    /// Schlüssel und Werten, damit er nach einem Sprachwechsel in der neuen Sprache erscheint.
    /// </summary>
    public sealed class ContainerException : Exception
    {
        public ContainerException(string key, params object[] values) : this(null, key, values) { }

        public ContainerException(Exception inner, string key, params object[] values)
            : base(key, inner)
        {
            Key = key;
            Values = values ?? new object[0];
        }

        /// <summary>Textschlüssel in Texte*.resx.</summary>
        public string Key { get; }

        public object[] Values { get; }

        /// <summary>Meldung in der aktiven Sprache.</summary>
        public string Text => Values.Length == 0 ? T(Key) : F(Key, Values);

        public override string Message => Text;
    }
}
