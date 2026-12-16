namespace FritzManager
{
    /// <summary>
    /// Description of Task
    /// </summary>
    public class Task
    {
        #region TaskAction enum

        public enum TaskAction
        {
            RefreshSession,
            SynchronizePhoneBook,
            LoadCallListItems,
            LoadVoiceBoxItems,
            UpdateGUIProperties,
            SynchronizeContactImages,
            CleanUpTempFiles,
            RefreshView
        }

        #endregion

        public TaskAction action;
        public object[] param;

        public Task(TaskAction a, object[] param)
        {
            this.action = a;
            this.param = param;
        }
    }
}
