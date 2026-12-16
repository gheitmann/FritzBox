using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;

namespace FritzManager
{
    /// <summary>
    /// Description of BackGroundWorker
    /// </summary>
    public class BackGroundWorker
    {
        public bool Running { get; private set; }

        private static Logger Log = LoggerFactory.getLogger("BackGroundWorker");
        private FritzBox.FritzBox plugin;
        private BlockingQueue queue = new BlockingQueue();

        public BackGroundWorker(FritzBox.FritzBox plugin)
        {
            this.plugin = plugin;
            Running = true;
        }

        public void EnqueueTask(Task _task)  
        {
            try
            {
                Queue _queue = (Queue)queue.Clone(); // queue is copied to avoid exception when queue is changed during foreach enumeration

                // check if task is already in queue
                foreach (Task task in _queue)
                {
                    if (task.action == _task.action) return;
                }

                queue.Enqueue(_task);
            }
            catch(Exception e)
            {
                Log.Error("Task {0} couldn't be queued. Error: {1}", _task.action, e.Message);
            }
        }

        public void Run()
        {
            Log.Debug("Starting");

            while (Running)
            {
                Task task = (Task)queue.Dequeue();

                switch (task.action)
                {
                    case Task.TaskAction.LoadCallListItems:
                        Log.Debug("Running call list load task");
                        plugin.LoadCallListData();
                        break;

                    case Task.TaskAction.SynchronizePhoneBook:
                        Log.Debug("Running phone book synchronization task");
                        plugin.SynchronizePhoneBook();
                        break;

                    case Task.TaskAction.LoadVoiceBoxItems:
                        Log.Debug("Running voice box load task");
                        plugin.LoadVoiceBoxItems();
                        break;

                    case Task.TaskAction.UpdateGUIProperties:
                        Log.Debug("Running GUI properties update task");
                        plugin.UpdateGUIProperties();
                        break;

                    case Task.TaskAction.SynchronizeContactImages:
                        Log.Debug("Running contact images synchronization task");
                        plugin.SynchronizeContactImages();
                        break;

                    case Task.TaskAction.CleanUpTempFiles:
                        Log.Debug("Running temp file cleanup task");
                        plugin.CleanupTempFiles();
                        break;

                    case Task.TaskAction.RefreshView:
                        Log.Debug("Running refresh view task");
                        plugin.RefreshView(FritzBox.Settings.CurrentMode);
                        break;
                }
            }
        }

        public void Stop()
        {
            Log.Debug("Stopping");
            Running = false;
        }
    }
}