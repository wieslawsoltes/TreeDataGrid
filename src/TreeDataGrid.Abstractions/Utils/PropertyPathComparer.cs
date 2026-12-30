using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq.Expressions;
using System.Reflection;

namespace TreeDataGrid.Abstractions.Utils
{
    /// <summary>
    /// Cached reflection/expression property-path evaluator and null-safe comparer for SortMemberPath sorting.
    /// </summary>
    internal static class PropertyPathComparer
    {
        private static readonly ConcurrentDictionary<(Type Type, string Path), Func<object, object?>> s_accessors = new();

        public static Comparison<TModel?> Create<TModel>(string sortMemberPath, ListSortDirection direction)
        {
            if (string.IsNullOrWhiteSpace(sortMemberPath))
                throw new ArgumentException("SortMemberPath must not be empty.", nameof(sortMemberPath));

            var path = sortMemberPath.Trim();
            var descending = direction == ListSortDirection.Descending;

            return descending
                ? (x, y) => CompareModels(y, x, path)
                : (x, y) => CompareModels(x, y, path);
        }

        public static object? GetValue(object? instance, string path)
        {
            if (instance is null || string.IsNullOrWhiteSpace(path))
                return null;

            var accessor = s_accessors.GetOrAdd((instance.GetType(), path), static key => BuildAccessor(key.Type, key.Path));
            return accessor(instance);
        }

        internal static int CompareValues(object? a, object? b)
        {
            if (ReferenceEquals(a, b))
                return 0;
            if (a is null)
                return -1;
            if (b is null)
                return 1;

            if (a is string sa && b is string sb)
                return string.Compare(sa, sb, CultureInfo.CurrentCulture, CompareOptions.None);

            try
            {
                return Comparer.Default.Compare(a, b);
            }
            catch (ArgumentException)
            {
                return string.Compare(a.ToString(), b.ToString(), StringComparison.Ordinal);
            }
        }

        private static int CompareModels<TModel>(TModel? x, TModel? y, string path)
        {
            if (ReferenceEquals(x, y))
                return 0;
            if (x is null)
                return -1;
            if (y is null)
                return 1;

            var a = GetValue(x, path);
            var b = GetValue(y, path);
            return CompareValues(a, b);
        }

        private static Func<object, object?> BuildAccessor(Type rootType, string path)
        {
            var segments = path.Split('.');
            var members = new MemberInfo[segments.Length];
            var currentType = rootType;

            for (var i = 0; i < segments.Length; ++i)
            {
                var name = segments[i].Trim();
                if (name.Length == 0)
                    return static _ => null;

                var member = FindMember(currentType, name);
                if (member is null && Nullable.GetUnderlyingType(currentType) is { } underlyingType)
                {
                    member = FindMember(underlyingType, name);
                }

                if (member is null)
                    return static _ => null;

                members[i] = member;
                currentType = member switch
                {
                    PropertyInfo p => p.PropertyType,
                    FieldInfo f => f.FieldType,
                    _ => typeof(object),
                };
            }

            try
            {
                return CompileAccessor(rootType, members);
            }
            catch
            {
                return instance => EvaluateMembers(instance, members);
            }
        }

        private static MemberInfo? FindMember(Type type, string name)
        {
            const BindingFlags DeclaredFlags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly;

            for (var current = type; current is not null; current = current.BaseType)
            {
                var property = current.GetProperty(name, DeclaredFlags);
                if (property is not null && property.GetIndexParameters().Length == 0 && property.GetMethod is not null)
                    return property;

                var field = current.GetField(name, DeclaredFlags);
                if (field is not null)
                    return field;
            }

            if (type.IsInterface)
            {
                foreach (var iface in type.GetInterfaces())
                {
                    var property = iface.GetProperty(name, DeclaredFlags);
                    if (property is not null && property.GetIndexParameters().Length == 0 && property.GetMethod is not null)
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

                    if (!temp.Type.IsValueType || Nullable.GetUnderlyingType(temp.Type) is not null)
                    {
                        statements.Add(Expression.IfThen(
                            Expression.Equal(temp, Expression.Constant(null, temp.Type)),
                            Expression.Return(returnLabel, Expression.Constant(null, typeof(object)))));

                        var nextMember = members[i + 1];
                        var underlying = Nullable.GetUnderlyingType(temp.Type);
                        current = underlying is not null && nextMember.DeclaringType != temp.Type
                            ? Expression.Property(temp, "Value")
                            : temp;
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
