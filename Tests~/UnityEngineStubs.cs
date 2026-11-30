using System;
using System.Collections.Generic;

namespace UnityEngine
{
    [Flags]
    public enum HideFlags
    {
        None = 0,
        HideAndDontSave = 61
    }

    public sealed class HeaderAttribute : Attribute
    {
        public HeaderAttribute(string header) { }
    }

    public sealed class SerializeField : Attribute { }

    public class Object
    {
        public static void DontDestroyOnLoad(Object target) { }
    }

    public class Component : Object { }

    public class Behaviour : Component { }

    public class MonoBehaviour : Behaviour { }

    public sealed class GameObject : Object
    {
        public string name;
        public HideFlags hideFlags;
        public GameObject(string name) { this.name = name; }
        public T AddComponent<T>() where T : new() { return new T(); }
    }

    public static class Debug
    {
        public static readonly List<string> Logs = new List<string>();
        public static void Log(object message) { Logs.Add("LOG:" + message); }
        public static void LogWarning(object message) { Logs.Add("WARN:" + message); }
        public static void LogException(Exception ex) { Logs.Add("EX:" + ex.Message); }
    }

    public class AndroidJavaObject : IDisposable
    {
        public string ClassName { get; private set; }
        public static readonly List<KeyValuePair<string, object[]>> RecordedStaticCalls = new List<KeyValuePair<string, object[]>>();
        public static AndroidJavaObject FakeCurrentActivity = new AndroidJavaObject("android.app.Activity");

        public AndroidJavaObject(string className)
        {
            ClassName = className;
        }

        public T GetStatic<T>(string fieldName)
        {
            if (ClassName == "com.unity3d.player.UnityPlayer" && fieldName == "currentActivity")
            {
                return (T)(object)FakeCurrentActivity;
            }
            return default(T);
        }

        public void CallStatic(string methodName, params object[] args)
        {
            RecordedStaticCalls.Add(new KeyValuePair<string, object[]>(ClassName + "." + methodName, args));
        }

        public void Dispose() { }
    }

    public sealed class AndroidJavaClass : AndroidJavaObject
    {
        public AndroidJavaClass(string className) : base(className) { }
    }

    public class AndroidJavaProxy
    {
        public string InterfaceName { get; private set; }
        public AndroidJavaProxy(string javaInterface)
        {
            InterfaceName = javaInterface;
        }
    }
}
