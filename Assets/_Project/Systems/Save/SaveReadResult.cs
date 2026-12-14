namespace MrWashee.Save
{
    /// <summary>Okuma sonucu: <see cref="Status"/> <c>Ok</c> ise <see cref="File"/> dolu.</summary>
    public sealed class SaveReadResult
    {
        public SaveReadStatus Status { get; }
        public SaveFile File { get; }

        /// <summary>Geliştirici için açıklama (log); ekranda gösterilmez.</summary>
        public string Error { get; }

        private SaveReadResult(SaveReadStatus status, SaveFile file, string error)
        {
            Status = status;
            File = file;
            Error = error;
        }

        public static SaveReadResult Success(SaveFile file) => new SaveReadResult(SaveReadStatus.Ok, file, null);

        public static SaveReadResult Fail(SaveReadStatus status, string error) => new SaveReadResult(status, null, error);
    }
}
