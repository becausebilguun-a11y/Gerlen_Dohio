using System;

namespace TrafficSim
{
    // =====================================================================
    // 1. Queue - холбоост жагсаалтаар (Linked list). FIFO.
    // =====================================================================
    public class LinkedQueue<T>
    {
        private class Node
        {
            public T Value;
            public Node Next;
        }

        private Node head;   // эхний элемент (түрүүлж гарна)
        private Node tail;   // сүүлийн элемент
        private int count;

        public int Count { get { return count; } }
        public bool IsEmpty { get { return count == 0; } }

        // O(1)
        public void Enqueue(T item)
        {
            Node n = new Node();
            n.Value = item;
            if (tail == null) head = n;
            else tail.Next = n;
            tail = n;
            count++;
        }

        // O(1)
        public T Dequeue()
        {
            if (head == null) throw new InvalidOperationException("Дараалал хоосон");
            T value = head.Value;
            head = head.Next;
            if (head == null) tail = null;
            count--;
            return value;
        }

        // O(1)
        public T Peek()
        {
            if (head == null) throw new InvalidOperationException("Дараалал хоосон");
            return head.Value;
        }

        // O(n) - хайх
        public bool Contains(Predicate<T> match)
        {
            Node cur = head;
            while (cur != null)
            {
                if (match(cur.Value)) return true;
                cur = cur.Next;
            }
            return false;
        }

        // O(n) - таарсан эхний элементийг устгана
        public bool Remove(Predicate<T> match)
        {
            Node prev = null;
            Node cur = head;
            while (cur != null)
            {
                if (match(cur.Value))
                {
                    if (prev == null) head = cur.Next;
                    else prev.Next = cur.Next;
                    if (cur == tail) tail = prev;
                    count--;
                    return true;
                }
                prev = cur;
                cur = cur.Next;
            }
            return false;
        }

        public void Clear()
        {
            head = null;
            tail = null;
            count = 0;
        }
    }

    // =====================================================================
    // 2. Stack - массиваар. LIFO. Дүүрвэл 2 дахин томорно.
    // =====================================================================
    public class ArrayStack<T>
    {
        private T[] items;
        private int count;

        public ArrayStack(int capacity = 4)
        {
            if (capacity < 1) capacity = 1;
            items = new T[capacity];
        }

        public int Count { get { return count; } }
        public int Capacity { get { return items.Length; } }
        public bool IsEmpty { get { return count == 0; } }

        // O(1), дүүрсэн үед нэг удаа O(n)
        public void Push(T item)
        {
            if (count == items.Length)
            {
                T[] bigger = new T[items.Length * 2];
                for (int i = 0; i < count; i++) bigger[i] = items[i];
                items = bigger;
            }
            items[count++] = item;
        }

        // O(1)
        public T Pop()
        {
            if (count == 0) throw new InvalidOperationException("Стек хоосон");
            count--;
            T value = items[count];
            items[count] = default(T);
            return value;
        }

        // O(1)
        public T Peek()
        {
            if (count == 0) throw new InvalidOperationException("Стек хоосон");
            return items[count - 1];
        }

        // O(n) - хайх
        public bool Contains(Predicate<T> match)
        {
            for (int i = 0; i < count; i++)
                if (match(items[i])) return true;
            return false;
        }

        public void Clear()
        {
            for (int i = 0; i < count; i++) items[i] = default(T);
            count = 0;
        }
    }

    // =====================================================================
    // 3. Graph - зэргэлдээ матрицаар (adjacency matrix).
    //    Зангилаа бүр "хаагдсан" (blocked) байж болно.
    //    Уулзварт: зангилаа = чиглэл, ирмэг = хамт ногоон асах чиглэлүүд.
    // =====================================================================
    public class Graph
    {
        private readonly bool[,] edges;
        private readonly bool[] blocked;
        private readonly int n;

        public Graph(int nodeCount)
        {
            n = nodeCount;
            edges = new bool[n, n];
            blocked = new bool[n];
        }

        private void Check(int u)
        {
            if (u < 0 || u >= n) throw new ArgumentOutOfRangeException("u");
        }

        // O(1). Аль хэдийн байвал false.
        public bool AddEdge(int u, int v)
        {
            Check(u); Check(v);
            if (u == v || edges[u, v]) return false;
            edges[u, v] = true;
            edges[v, u] = true;
            return true;
        }

        // O(1). Байхгүй бол false.
        public bool RemoveEdge(int u, int v)
        {
            Check(u); Check(v);
            if (!edges[u, v]) return false;
            edges[u, v] = false;
            edges[v, u] = false;
            return true;
        }

        // O(1)
        public bool HasEdge(int u, int v)
        {
            Check(u); Check(v);
            return edges[u, v];
        }

        // O(1)
        public void SetBlocked(int u, bool value)
        {
            Check(u);
            blocked[u] = value;
        }

        public bool IsBlocked(int u)
        {
            Check(u);
            return blocked[u];
        }
    }
}
