using System;
using System.Collections.Generic;
namespace UnityEngine
{
    public class Object { public string name; }
    public class ScriptableObject : Object { }
    public class GameObject : Object
    {
        public readonly List<Component> components = new List<Component>();
        public T Attach<T>(T component) where T : Component { component.gameObject = this; components.Add(component); return component; }
    }
    public class Component : Object
    {
        public GameObject gameObject;
        public T GetComponent<T>() where T : Component => (T)gameObject.components.Find(c => c is T);
    }
    public class Behaviour : Component { public bool enabled = true; }
    public class MonoBehaviour : Behaviour { }
    public class CreateAssetMenuAttribute : Attribute { public string fileName; public string menuName; }
    public class DisallowMultipleComponent : Attribute { }
    public class RequireComponent : Attribute { public RequireComponent(Type type) {} }
    public class SerializeField : Attribute { }
    public class HideInInspector : Attribute { }
    public class AddComponentMenu : Attribute { public AddComponentMenu(string text) {} }
    public class MinAttribute : Attribute { public MinAttribute(float value) {} }
    public class TooltipAttribute : Attribute { public TooltipAttribute(string text) {} }
    public static class Time { public static float deltaTime; }
    public static class Debug { public static void LogError(object value, Object context) { throw new Exception(value.ToString()); } }
}