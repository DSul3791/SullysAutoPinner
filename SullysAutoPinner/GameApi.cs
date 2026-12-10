using System;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace SullysAutoPinner
{
    /// <summary>
    /// Calls into the game whose signatures change between Valheim versions. A direct call compiled against
    /// one version throws MissingMethodException on another (Minimap.AddPin gained parameters in Valheim 1.0),
    /// so these are looked up by name and the extra parameters get their defaults.
    /// </summary>
    public static class GameApi
    {
        private static MethodInfo _addPin;
        private static ParameterInfo[] _addPinParams;

        public static Minimap.PinData AddPin(Vector3 pos, Minimap.PinType type, string name, bool save, bool isChecked)
        {
            if (Minimap.instance == null) return null;
            if (_addPin == null)
            {
                _addPin = typeof(Minimap).GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                    .Where(m => m.Name == "AddPin" && m.ReturnType == typeof(Minimap.PinData))
                    .Where(m =>
                    {
                        var p = m.GetParameters();
                        return p.Length >= 5 && p[0].ParameterType == typeof(Vector3) && p[1].ParameterType == typeof(Minimap.PinType) &&
                               p[2].ParameterType == typeof(string) && p[3].ParameterType == typeof(bool) && p[4].ParameterType == typeof(bool);
                    })
                    .OrderBy(m => m.GetParameters().Length)
                    .FirstOrDefault();
                if (_addPin == null) throw new MissingMethodException("Minimap.AddPin not found");
                _addPinParams = _addPin.GetParameters();
            }

            var values = new object[_addPinParams.Length];
            values[0] = pos;
            values[1] = type;
            values[2] = name;
            values[3] = save;
            values[4] = isChecked;
            for (int i = 5; i < values.Length; i++) values[i] = DefaultFor(_addPinParams[i]);
            return _addPin.Invoke(Minimap.instance, values) as Minimap.PinData;
        }

        public static object DefaultFor(ParameterInfo p)
        {
            if (p.HasDefaultValue && p.DefaultValue != DBNull.Value && p.DefaultValue != null) return p.DefaultValue;
            return p.ParameterType.IsValueType ? Activator.CreateInstance(p.ParameterType) : null;
        }
    }
}
