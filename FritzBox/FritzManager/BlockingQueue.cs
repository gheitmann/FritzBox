using System.Threading;

namespace System.Collections
{
    /// <summary>
    /// Same as Queue except Dequeue function blocks until there is
    /// an object to return.
    /// Note: This class does not need to be synchronized
    /// </summary>
    public class BlockingQueue : Queue
    {
        /// <summary>
        /// Remove all objects from the Queue.
        /// </summary>
        public override void Clear()
        {
            lock (base.SyncRoot)
            {
                base.Clear();
            }
        }

        /// <summary>
        /// Removes and returns the object at the beginning of the Queue.
        /// </summary>
        /// <returns>Object in queue.</returns>
        public override object Dequeue()
        {
            lock (base.SyncRoot)
            {
                while (base.Count == 0)
                {
                    Monitor.Wait(base.SyncRoot);
                }

                return base.Dequeue();
            }
        }

        /// <summary>
        /// Adds an object to the end of the Queue.
        /// </summary>
        /// <param name="obj">Object to put in queue</param>
        public override void Enqueue(object obj)
        {
            lock (base.SyncRoot)
            {
                base.Enqueue(obj);

                Monitor.Pulse(base.SyncRoot);
            }
        }
    }
}