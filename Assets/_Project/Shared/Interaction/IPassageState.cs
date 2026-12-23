namespace MrWashee.Shared
{
    /// <summary>
    /// Gazinoya açılan gizli geçidin durumu (docs/26 §2: depodaki dönen dolap). <c>Venue</c> uygular; ses (Audio,
    /// boğukluk) ve ileride şüphe kuralları buradan okur. Her makinede okunabilir (durum host'tan senkron).
    /// </summary>
    public interface IPassageState
    {
        /// <summary>Geçit açık mı (dolap gazinoya dönük, ses ve görüş geçer).</summary>
        bool IsOpen { get; }
    }
}
