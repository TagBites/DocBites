using System;
using System.Collections.Generic;
using System.Linq;

namespace TagBites
{
    internal static class CollectionHelper
    {
        public static IEnumerable<T> GetRecursive<T>(T root, Func<T, T> getNextElement)
        {
            for (var i = root; i != null; i = getNextElement(i))
                yield return i;
        }
        public static IEnumerable<T> GetRecursive<T>(IEnumerable<T> roots, Func<T, T> getNextElement)
        {
            foreach (var root in roots)
                for (var i = root; i != null; i = getNextElement(i))
                    yield return i;
        }
        public static IEnumerable<T> GetRecursive<T>(T root, Func<T, IEnumerable<T>> getNextElements)
        {
            return root != null
                ? GetRecursive(new[] { root }, getNextElements)
                : Enumerable.Empty<T>();
        }
        public static IEnumerable<T> GetRecursive<T>(IEnumerable<T> roots, Func<T, IEnumerable<T>> getNextElements)
        {
            var stack = new Stack<T>(roots);
            while (stack.Count > 0)
            {
                var element = stack.Pop();
                yield return element;

                var childItems = getNextElements(element);
                if (childItems != null)
                    foreach (var next in childItems)
                        stack.Push(next);
            }
        }

        public static IEnumerable<TI> GetRecursive<T, TI>(T root, Func<T, T> getNextElement, Func<T, TI> getItem)
        {
            for (var i = root; i != null; i = getNextElement(i))
                yield return getItem(i);
        }
        public static IEnumerable<TI> GetRecursive<T, TI>(IEnumerable<T> roots, Func<T, T> getNextElement, Func<T, TI> getItem)
        {
            foreach (var root in roots)
                for (var i = root; i != null; i = getNextElement(i))
                    yield return getItem(i);
        }
        public static IEnumerable<TI> GetRecursive<T, TI>(T root, Func<T, IEnumerable<T>> getNextElements, Func<T, TI> getItem)
        {
            return root != null
                ? GetRecursive(new[] { root }, getNextElements, getItem)
                : Enumerable.Empty<TI>();
        }
        public static IEnumerable<TI> GetRecursive<T, TI>(IEnumerable<T> roots, Func<T, IEnumerable<T>> getNextElements, Func<T, TI> getItem)
        {
            var stack = new Stack<T>(roots);
            while (stack.Count > 0)
            {
                var element = stack.Pop();
                yield return getItem(element);

                var childItems = getNextElements(element);
                if (childItems != null)
                    foreach (var next in childItems)
                        stack.Push(next);
            }
        }
        public static IEnumerable<TI> GetRecursiveMany<T, TI>(T root, Func<T, IEnumerable<T>> getNextElements, Func<T, IEnumerable<TI>> getItems)
        {
            return root != null
                ? GetRecursiveMany(new[] { root }, getNextElements, getItems)
                : Enumerable.Empty<TI>();
        }
        public static IEnumerable<TI> GetRecursiveMany<T, TI>(IEnumerable<T> roots, Func<T, IEnumerable<T>> getNextElements, Func<T, IEnumerable<TI>> getItems)
        {
            var stack = new Stack<T>(roots);
            while (stack.Count > 0)
            {
                var element = stack.Pop();
                var items = getItems(element);

                if (items != null)
                    foreach (var item in items)
                        yield return item;

                var childItems = getNextElements(element);
                if (childItems != null)
                    foreach (var next in childItems)
                        stack.Push(next);
            }
        }
        public static IEnumerable<TI> GetRecursiveMany<T, TI>(T root, Func<T, T> getNextElement, Func<T, IEnumerable<TI>> getItems)
        {
            for (var i = root; i != null; i = getNextElement(i))
                foreach (var item in getItems(i))
                    yield return item;
        }
        public static IEnumerable<TI> GetRecursiveMany<T, TI>(IEnumerable<T> roots, Func<T, T> getNextElement, Func<T, IEnumerable<TI>> getItems)
        {
            foreach (var root in roots)
                for (var i = root; i != null; i = getNextElement(i))
                    foreach (var item in getItems(i))
                        yield return item;
        }
    }
}
