using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Linq.Expressions;
using System.Reflection;

namespace TreeDataGrid.Abstractions.Utils
{
    /// <summary>
    /// Cached reflection/expression property-path evaluator and zero-boxing null-safe comparer for SortMemberPath sorting.
    /// </summary>
    internal static class PropertyPathComparer
    {
        private static readonly ConcurrentDictionary<(Type Type, string Path), Func<object, object?>> s_accessors = new();
        private static readonly ConcurrentDictionary<(Type Type, string Path), Comparison<object>> s_comparers = new();
        private static readonly MethodInfo s_createTypedComparerMethod =
            typeof(PropertyPathComparer).GetMethod(nameof(CreateTypedComparer), BindingFlags.Static | BindingFlags.NonPublic)!;

        public static Comparison<TModel?> Create<TModel>(string sortMemberPath, ListSortDirection direction)
        {
            if (string.IsNullOrWhiteSpace(sortMemberPath))
                throw new ArgumentException("SortMemberPath must not be empty.", nameof(sortMemberPath));

            var path = sortMemberPath.Trim();
            var descending = direction == ListSortDirection.Descending;
            Type? cachedType = null;
            Comparison<object>? cachedComparison = null;

            return descending
                ? (x, y) => CompareModels(y, x, path, ref cachedType, ref cachedComparison)
                : (x, y) => CompareModels(x, y, path, ref cachedType, ref cachedComparison);
        }

        public static object? GetValue(object? instance, string path)
        {
            if (instance is null || string.IsNullOrWhiteSpace(path))
                return null;

            var trimmed = path.Trim();
            var accessor = s_accessors.GetOrAdd((instance.GetType(), trimmed), static key => BuildAccessor(key.Type, key.Path));
            return accessor(instance);
        }

        [UnconditionalSuppressMessage("Trimming", "IL2075", Justification = "Fallback generic IComparable<T> lookup on already-instantiated runtime values.")]
        internal static int CompareValues(object? a, object? b)
        {
            if (ReferenceEquals(a, b))
                return 0;
            if (a is null)
                return -1;
            if (b is null)
                return 1;

            if (a is string sa && b is string sb)
                return CompareStrings(sa, sb);

            var typeA = a.GetType();
            if (typeA == b.GetType())
            {
                if (a is IComparable comparable)
                    return comparable.CompareTo(b);

                var genericComparable = typeof(IComparable<>).MakeGenericType(typeA);
                if (genericComparable.IsAssignableFrom(typeA))
                {
                    var compareTo = genericComparable.GetMethod(nameof(IComparable.CompareTo), new[] { typeA });
                    if (compareTo is not null)
                        return (int)compareTo.Invoke(a, new[] { b })!;
                }

                return string.Compare(a.ToString(), b.ToString(), StringComparison.Ordinal);
            }

            if (a is IComparable && b is IComparable)
            {
                try
                {
                    return Comparer.Default.Compare(a, b);
                }
                catch (ArgumentException)
                {
                }
            }

            return string.Compare(a.ToString(), b.ToString(), StringComparison.Ordinal);
        }

        private static int CompareStrings(string? a, string? b)
        {
            if (ReferenceEquals(a, b))
                return 0;
            if (a is null)
                return -1;
            if (b is null)
                return 1;

            return string.Compare(a, b, CultureInfo.CurrentCulture, CompareOptions.None);
        }

        private static int CompareModels<TModel>(
            TModel? x,
            TModel? y,
            string path,
            ref Type? cachedType,
            ref Comparison<object>? cachedComparison)
        {
            if (ReferenceEquals(x, y))
                return 0;
            if (x is null)
                return -1;
            if (y is null)
                return 1;

            var xType = x.GetType();
            var yType = y.GetType();

            if (ReferenceEquals(xType, yType))
            {
                Comparison<object> comparison;
                if (ReferenceEquals(xType, cachedType) && cachedComparison is not null)
                {
                    comparison = cachedComparison;
                }
                else
                {
                    comparison = s_comparers.GetOrAdd((xType, path), static key => BuildComparer(key.Type, key.Path));
                    cachedType = xType;
                    cachedComparison = comparison;
                }

                return comparison(x, y);
            }

            var a = GetValue(x, path);
            var b = GetValue(y, path);
            return CompareValues(a, b);
        }

        private static MemberInfo[]? ResolveMembers(Type rootType, string path, out Type leafType)
        {
            leafType = typeof(object);
            var segments = path.Split('.');
            var members = new MemberInfo[segments.Length];
            var currentType = rootType;

            for (var i = 0; i < segments.Length; ++i)
            {
                var name = segments[i].Trim();
                if (name.Length == 0)
                    return null;

                var member = FindMember(currentType, name);
                if (member is null && Nullable.GetUnderlyingType(currentType) is { } underlyingType)
                {
                    member = FindMember(underlyingType, name);
                }

                if (member is null)
                    return null;

                members[i] = member;
                currentType = member switch
                {
                    PropertyInfo p => p.PropertyType,
                    FieldInfo f => f.FieldType,
                    _ => typeof(object),
                };
            }

            leafType = currentType;
            return members;
        }

        private static Func<object, object?> BuildAccessor(Type rootType, string path)
        {
            var members = ResolveMembers(rootType, path, out _);
            if (members is null)
                return static _ => null;

            try
            {
                return CompileAccessor(rootType, members);
            }
            catch
            {
                return instance => EvaluateMembers(instance, members);
            }
        }

        [DynamicDependency(DynamicallyAccessedMemberTypes.NonPublicMethods, typeof(PropertyPathComparer))]
        [UnconditionalSuppressMessage("Trimming", "IL2060", Justification = "SortMemberPath creates a typed comparer for the resolved property type and falls back to object comparison on failure.")]
        private static Comparison<object> BuildComparer(Type rootType, string path)
        {
            var members = ResolveMembers(rootType, path, out var leafType);
            if (members is null)
                return static (_, _) => 0;

            try
            {
                return (Comparison<object>)s_createTypedComparerMethod
                    .MakeGenericMethod(leafType)
                    .Invoke(null, new object[] { rootType, members })!;
            }
            catch
            {
                var accessor = BuildAccessor(rootType, path);
                return (x, y) => CompareValues(accessor(x), accessor(y));
            }
        }

        private static Comparison<object> CreateTypedComparer<TProp>(Type rootType, MemberInfo[] members)
        {
            var propType = typeof(TProp);
            var getter = CompileTypedTryGet<TProp>(rootType, members);

            if (propType == typeof(string))
            {
                var stringGetter = (TryGetValueDelegate<string?>)(object)getter;
                return (x, y) =>
                {
                    var hasX = stringGetter(x, out var a);
                    var hasY = stringGetter(y, out var b);
                    if (!hasX)
                        return hasY ? -1 : 0;
                    if (!hasY)
                        return 1;
                    return CompareStrings(a, b);
                };
            }

            if (propType == typeof(object))
            {
                var objGetter = (TryGetValueDelegate<object?>)(object)getter;
                return (x, y) =>
                {
                    var hasX = objGetter(x, out var a);
                    var hasY = objGetter(y, out var b);
                    if (!hasX)
                        return hasY ? -1 : 0;
                    if (!hasY)
                        return 1;
                    return CompareValues(a, b);
                };
            }

            var effectiveType = Nullable.GetUnderlyingType(propType) ?? propType;
            var isComparable =
                typeof(IComparable<>).MakeGenericType(effectiveType).IsAssignableFrom(effectiveType) ||
                typeof(IComparable).IsAssignableFrom(effectiveType);

            if (isComparable)
            {
                var comparer = Comparer<TProp>.Default;
                return (x, y) =>
                {
                    var hasX = getter(x, out var a);
                    var hasY = getter(y, out var b);
                    if (!hasX)
                        return hasY ? -1 : 0;
                    if (!hasY)
                        return 1;
                    return comparer.Compare(a, b);
                };
            }

            return (x, y) =>
            {
                var hasX = getter(x, out var a);
                var hasY = getter(y, out var b);
                if (!hasX)
                    return hasY ? -1 : 0;
                if (!hasY)
                    return 1;
                if (a is null)
                    return b is null ? 0 : -1;
                if (b is null)
                    return 1;
                return string.Compare(a.ToString(), b.ToString(), StringComparison.Ordinal);
            };
        }

        private delegate bool TryGetValueDelegate<TProp>(object instance, out TProp value);

        private static TryGetValueDelegate<TProp> CompileTypedTryGet<TProp>(Type rootType, MemberInfo[] members)
        {
            var instanceParam = Expression.Parameter(typeof(object), "instance");
            var valueParam = Expression.Parameter(typeof(TProp).MakeByRefType(), "value");
            var returnLabel = Expression.Label(typeof(bool));
            var variables = new List<ParameterExpression>();
            var statements = new List<Expression>();

            Expression current = Expression.Convert(instanceParam, rootType);

            for (var i = 0; i < members.Length; ++i)
            {
                var member = members[i];
                var memberAccess = member switch
                {
                    PropertyInfo p => (Expression)Expression.Property(current, p),
                    FieldInfo f => Expression.Field(current, f),
                    _ => throw new NotSupportedException(),
                };

                if (i < members.Length - 1)
                {
                    var temp = Expression.Variable(memberAccess.Type, $"v{i}");
                    variables.Add(temp);
                    statements.Add(Expression.Assign(temp, memberAccess));

                    var nextMember = members[i + 1];
                    var underlying = Nullable.GetUnderlyingType(temp.Type);
                    if (!temp.Type.IsValueType)
                    {
                        statements.Add(Expression.IfThen(
                            Expression.Equal(temp, Expression.Constant(null, temp.Type)),
                            Expression.Block(
                                Expression.Assign(valueParam, Expression.Default(typeof(TProp))),
                                Expression.Return(returnLabel, Expression.Constant(false)))));
                        current = temp;
                    }
                    else if (underlying is not null && nextMember.DeclaringType != temp.Type)
                    {
                        statements.Add(Expression.IfThen(
                            Expression.Equal(temp, Expression.Constant(null, temp.Type)),
                            Expression.Block(
                                Expression.Assign(valueParam, Expression.Default(typeof(TProp))),
                                Expression.Return(returnLabel, Expression.Constant(false)))));
                        current = Expression.Convert(temp, underlying);
                    }
                    else
                    {
                        current = temp;
                    }
                }
                else
                {
                    current = memberAccess;
                }
            }

            if (current.Type != typeof(TProp))
                current = Expression.Convert(current, typeof(TProp));

            statements.Add(Expression.Assign(valueParam, current));
            statements.Add(Expression.Label(returnLabel, Expression.Constant(true)));

            var body = Expression.Block(typeof(bool), variables, statements);
            return Expression.Lambda<TryGetValueDelegate<TProp>>(body, instanceParam, valueParam).Compile();
        }

        [UnconditionalSuppressMessage("Trimming", "IL2070", Justification = "SortMemberPath resolves model members dynamically by string path; trimmed applications preserve model members or supply custom comparison delegates.")]
        private static MemberInfo? FindMember(Type type, string name)
        {
            const BindingFlags DeclaredFlags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly;

            for (var current = type; current is not null; current = current.BaseType)
            {
                var property = FindPublicNonIndexedProperty(current, name, DeclaredFlags);
                if (property is not null)
                    return property;

                var field = current.GetField(name, DeclaredFlags);
                if (field is not null)
                    return field;
            }

            if (type.IsInterface)
            {
                foreach (var iface in type.GetInterfaces())
                {
                    var property = FindPublicNonIndexedProperty(iface, name, DeclaredFlags);
                    if (property is not null)
                        return property;
                }
            }

            return null;
        }

        [UnconditionalSuppressMessage("Trimming", "IL2070", Justification = "SortMemberPath resolves public non-indexed properties dynamically by string path; trimmed applications preserve model properties or supply custom comparison delegates.")]
        private static PropertyInfo? FindPublicNonIndexedProperty(Type type, string name, BindingFlags flags)
        {
            var properties = type.GetProperties(flags);
            for (var i = 0; i < properties.Length; ++i)
            {
                var property = properties[i];
                if (string.Equals(property.Name, name, StringComparison.Ordinal) &&
                    property.GetIndexParameters().Length == 0 &&
                    property.GetGetMethod(nonPublic: false) is not null)
                {
                    return property;
                }
            }

            return null;
        }

        private static Func<object, object?> CompileAccessor(Type rootType, MemberInfo[] members)
        {
            var param = Expression.Parameter(typeof(object), "instance");
            var returnLabel = Expression.Label(typeof(object));
            var variables = new List<ParameterExpression>();
            var statements = new List<Expression>();

            Expression current = Expression.Convert(param, rootType);

            for (var i = 0; i < members.Length; ++i)
            {
                var member = members[i];
                var memberAccess = member switch
                {
                    PropertyInfo p => (Expression)Expression.Property(current, p),
                    FieldInfo f => Expression.Field(current, f),
                    _ => throw new NotSupportedException(),
                };

                if (i < members.Length - 1)
                {
                    var temp = Expression.Variable(memberAccess.Type, $"v{i}");
                    variables.Add(temp);
                    statements.Add(Expression.Assign(temp, memberAccess));

                    var nextMember = members[i + 1];
                    var underlying = Nullable.GetUnderlyingType(temp.Type);
                    if (!temp.Type.IsValueType)
                    {
                        statements.Add(Expression.IfThen(
                            Expression.Equal(temp, Expression.Constant(null, temp.Type)),
                            Expression.Return(returnLabel, Expression.Constant(null, typeof(object)))));
                        current = temp;
                    }
                    else if (underlying is not null && nextMember.DeclaringType != temp.Type)
                    {
                        statements.Add(Expression.IfThen(
                            Expression.Equal(temp, Expression.Constant(null, temp.Type)),
                            Expression.Return(returnLabel, Expression.Constant(null, typeof(object)))));
                        current = Expression.Convert(temp, underlying);
                    }
                    else
                    {
                        current = temp;
                    }
                }
                else
                {
                    current = memberAccess;
                }
            }

            var boxed = current.Type.IsValueType
                ? (Expression)Expression.Convert(current, typeof(object))
                : Expression.TypeAs(current, typeof(object));

            statements.Add(Expression.Label(returnLabel, boxed));

            var body = Expression.Block(typeof(object), variables, statements);
            return Expression.Lambda<Func<object, object?>>(body, param).Compile();
        }

        private static object? EvaluateMembers(object instance, MemberInfo[] members)
        {
            object? current = instance;
            for (var i = 0; i < members.Length && current is not null; ++i)
            {
                current = members[i] switch
                {
                    PropertyInfo p => p.GetValue(current),
                    FieldInfo f => f.GetValue(current),
                    _ => null,
                };
            }

            return current;
        }
    }
}
