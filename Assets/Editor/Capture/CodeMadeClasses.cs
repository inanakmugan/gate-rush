using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using UnityEngine;

namespace GateRush.Capture.Editor
{
    /// <summary>
    /// The engine classes that code makes by itself (Module 53): what it adds
    /// to an object, creates with <c>new</c> or names with <c>typeof</c>, and
    /// what those require. No scene shows that the game needs them, so a web
    /// build can lack one and only the browser would tell.
    /// </summary>
    /// <remarks>
    /// Read from the compiled methods, so no spelling in the source is missed.
    /// <c>typeof</c> counts because <c>new GameObject(name, typeof(T))</c> and
    /// <c>AddComponent(typeof(T))</c> name their types that way; it can list a
    /// class that is only asked for, never miss one that is made. A type
    /// handed over as a value from elsewhere is not seen, and a generic method
    /// that makes whatever type it is given is listed in
    /// <see cref="Unreadable"/>.
    /// </remarks>
    public sealed class CodeMadeClasses
    {
        // The game's own assemblies that make engine objects, and the
        // libraries it runs with that do.
        private static readonly string[] GameAssemblies =
        {
            "GateRush.Runtime", "GateRush.UI", "DOTween", "DOTween.Modules", "Unity.TextMeshPro", "UnityEngine.UI", "Unity.InputSystem"
        };

        private const BindingFlags Declared =
            BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        private const string EngineAssemblyStart = "UnityEngine.";
        private const string EngineAssemblyEnd = "Module";

        // The first byte of every two-byte instruction.
        private const byte TwoByteStart = 0xFE;

        private static readonly IReadOnlyDictionary<int, OpCode> OpCodesByValue = typeof(OpCodes)
            .GetFields(BindingFlags.Public | BindingFlags.Static)
            .Select(field => (OpCode)field.GetValue(null))
            .ToDictionary(code => (int)(ushort)code.Value);

        private readonly SortedDictionary<string, string> makers = new SortedDictionary<string, string>(StringComparer.Ordinal);
        private readonly Dictionary<string, Type> types = new Dictionary<string, Type>(StringComparer.Ordinal);
        private readonly HashSet<Type> followed = new HashSet<Type>();
        private readonly List<string> unreadable = new List<string>();

        private CodeMadeClasses()
        {
        }

        /// <summary>The engine classes, by full name.</summary>
        public IReadOnlyList<Type> Types => makers.Keys.Select(name => types[name]).ToList();

        /// <summary>Methods that make a type their caller chooses, which this cannot follow.</summary>
        public IReadOnlyList<string> Unreadable => unreadable;

        /// <summary>The first place found that makes <paramref name="type"/>, as "Type.Method" or "required by Type".</summary>
        /// <exception cref="KeyNotFoundException"><paramref name="type"/> is not one of <see cref="Types"/>.</exception>
        public string MakerOf(Type type) => makers[type.FullName];

        /// <summary>What the game and the libraries it runs with make.</summary>
        public static CodeMadeClasses OfTheGame() => Of(GameAssemblies.Select(Assembly.Load));

        /// <summary>What the methods of <paramref name="assemblies"/> make.</summary>
        public static CodeMadeClasses Of(IEnumerable<Assembly> assemblies) =>
            OfTypes(assemblies.SelectMany(assembly => assembly.GetTypes()));

        /// <summary>What the methods <paramref name="declaring"/> themselves declare make.</summary>
        public static CodeMadeClasses OfTypes(IEnumerable<Type> declaring)
        {
            var result = new CodeMadeClasses();
            foreach (var type in declaring)
            {
                foreach (var method in type.GetMethods(Declared).Cast<MethodBase>().Concat(type.GetConstructors(Declared)))
                {
                    result.Read(method);
                }
            }

            return result;
        }

        private void Read(MethodBase method)
        {
            var code = method.GetMethodBody()?.GetILAsByteArray();
            if (code == null)
            {
                return;
            }

            var maker = $"{method.DeclaringType.Name}.{method.Name}";
            var typeArguments = method.DeclaringType.IsGenericType ? method.DeclaringType.GetGenericArguments() : null;
            var methodArguments = method.IsGenericMethod ? method.GetGenericArguments() : null;
            for (var i = 0; i < code.Length;)
            {
                int value = code[i++];
                if (value == TwoByteStart)
                {
                    value = value << 8 | code[i++];
                }

                var instruction = OpCodesByValue[value];
                if (instruction.OperandType == OperandType.InlineMethod)
                {
                    var called = method.Module.ResolveMethod(BitConverter.ToInt32(code, i), typeArguments, methodArguments);
                    Add(MadeBy(instruction, called), maker);
                }
                else if (instruction.OperandType == OperandType.InlineTok && instruction == OpCodes.Ldtoken)
                {
                    // A generic parameter named here makes nothing by itself.
                    var named = method.Module.ResolveMember(BitConverter.ToInt32(code, i), typeArguments, methodArguments) as Type;
                    Add(named == null || named.IsGenericParameter ? null : named, maker);
                }

                i += OperandSize(instruction.OperandType, code, i);
            }
        }

        // The type a call makes; null when it makes none.
        private static Type MadeBy(OpCode instruction, MethodBase called)
        {
            if (instruction == OpCodes.Newobj)
            {
                return called.DeclaringType;
            }

            var isMaker = called.IsGenericMethod
                          && (called.Name == nameof(GameObject.AddComponent) || called.Name == nameof(ScriptableObject.CreateInstance))
                          && (called.DeclaringType == typeof(GameObject) || called.DeclaringType == typeof(ScriptableObject));
            return isMaker ? called.GetGenericArguments()[0] : null;
        }

        private void Add(Type type, string maker)
        {
            if (type == null)
            {
                return;
            }

            if (type.IsGenericParameter)
            {
                unreadable.Add(maker);
                return;
            }

            if (!typeof(UnityEngine.Object).IsAssignableFrom(type) || !followed.Add(type))
            {
                return;
            }

            if (IsEngineClass(type) && !makers.ContainsKey(type.FullName))
            {
                makers.Add(type.FullName, maker);
                types.Add(type.FullName, type);
            }

            foreach (RequireComponent required in type.GetCustomAttributes(typeof(RequireComponent), true))
            {
                var by = $"required by {type.Name}";
                Add(required.m_Type0, by);
                Add(required.m_Type1, by);
                Add(required.m_Type2, by);
            }
        }

        /// <summary>
        /// Whether <paramref name="type"/> stands for a class of its own in the
        /// engine: declared by one of the player's engine modules and not a
        /// script or an asset made of one, which are all one class there.
        /// </summary>
        private static bool IsEngineClass(Type type)
        {
            var assembly = type.Assembly.GetName().Name;
            return type != typeof(UnityEngine.Object)
                   && assembly.StartsWith(EngineAssemblyStart, StringComparison.Ordinal)
                   && assembly.EndsWith(EngineAssemblyEnd, StringComparison.Ordinal)
                   && !typeof(MonoBehaviour).IsAssignableFrom(type)
                   && !typeof(ScriptableObject).IsAssignableFrom(type);
        }

        /// <summary>The engine module that holds <paramref name="type"/>, by the name Unity's list of modules uses.</summary>
        /// <exception cref="ArgumentException"><paramref name="type"/> is not of an engine module.</exception>
        public static string ModuleOf(Type type)
        {
            var assembly = type.Assembly.GetName().Name;
            if (!assembly.StartsWith(EngineAssemblyStart, StringComparison.Ordinal)
                || !assembly.EndsWith(EngineAssemblyEnd, StringComparison.Ordinal))
            {
                throw new ArgumentException($"{type.FullName} is in {assembly}, which is no engine module.", nameof(type));
            }

            return assembly.Substring(EngineAssemblyStart.Length, assembly.Length - EngineAssemblyStart.Length - EngineAssemblyEnd.Length);
        }

        // The sizes are the file format's (ECMA-335, III.1.2 and VI.C.2).
        private static int OperandSize(OperandType operand, byte[] code, int at)
        {
            switch (operand)
            {
                case OperandType.InlineNone:
                    return 0;
                case OperandType.ShortInlineBrTarget:
                case OperandType.ShortInlineI:
                case OperandType.ShortInlineVar:
                    return sizeof(byte);
                case OperandType.InlineVar:
                    return sizeof(short);
                case OperandType.InlineI8:
                case OperandType.InlineR:
                    return sizeof(long);
                case OperandType.InlineSwitch:
                    return sizeof(int) + sizeof(int) * BitConverter.ToInt32(code, at);
                default:
                    return sizeof(int);
            }
        }
    }
}
