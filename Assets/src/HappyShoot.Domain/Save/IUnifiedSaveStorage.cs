namespace HappyShoot.Domain.Save
{
    /// <summary>
    /// Platform-agnostic persistence interface for UnifiedSaveData.
    /// </summary>
    public interface IUnifiedSaveStorage
    {
        UnifiedSaveData Load();
        void Save(UnifiedSaveData data);
        bool HasSave();
        void Delete();
    }

    /// <summary>
    /// In-memory unified storage for deterministic pure C# unit tests.
    /// </summary>
    public class MemoryUnifiedSaveStorage : IUnifiedSaveStorage
    {
        private UnifiedSaveData _data;

        public MemoryUnifiedSaveStorage(UnifiedSaveData initialData = null)
        {
            _data = initialData;
        }

        public UnifiedSaveData Load() => _data;

        public void Save(UnifiedSaveData data)
        {
            _data = data;
        }

        public bool HasSave() => _data != null;

        public void Delete()
        {
            _data = null;
        }
    }
}
