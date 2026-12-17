using System;
using MrWashee.Shared;

namespace MrWashee.Cctv
{
    /// <summary>
    /// CCTV monitörünün başı, düz C#, host (docs/21 "CCTV monitörü"): kim oturuyor, hangi kamera açık. Bir seferde
    /// bir kişi oturur. CCTV alınmadıysa ya da oyuncu izleyemiyorsa oturulmaz.
    /// </summary>
    public sealed class CctvDesk
    {
        private PlayerId _occupant;

        public CctvDesk(int cameraCount)
        {
            if (cameraCount < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(cameraCount), cameraCount, "En az bir kamera gerekir.");
            }

            CameraCount = cameraCount;
        }

        public int CameraCount { get; }

        public bool IsOccupied { get; private set; }

        /// <summary>Oturan oyuncu; boşken anlamsız.</summary>
        public PlayerId Occupant => _occupant;

        /// <summary>Açık kamera (0'dan).</summary>
        public int CameraIndex { get; private set; }

        public bool IsWatching(PlayerId player) => IsOccupied && _occupant.Equals(player);

        /// <param name="owned">CCTV alındı mı.</param>
        /// <param name="allowed">Bu oyuncu izleyebilir mi (hile tespitçisi; rol boşsa herkes).</param>
        public bool CanSit(bool owned, bool allowed) => owned && allowed && !IsOccupied;

        /// <summary>Oturur; kamera ilk kameraya döner.</summary>
        public bool TrySit(PlayerId player, bool owned, bool allowed)
        {
            if (!CanSit(owned, allowed))
            {
                return false;
            }

            _occupant = player;
            IsOccupied = true;
            CameraIndex = 0;
            return true;
        }

        /// <summary>Oturan kalkar (yalnızca kendisi).</summary>
        public bool Leave(PlayerId player)
        {
            if (!IsWatching(player))
            {
                return false;
            }

            Clear();
            return true;
        }

        /// <summary>Oyuncu oyundan çıktıysa ya da CCTV kalmadıysa başı boşaltır.</summary>
        public void Clear()
        {
            IsOccupied = false;
            _occupant = default;
            CameraIndex = 0;
        }

        /// <summary>1/2/3: kamerayı seçer.</summary>
        public bool SelectCamera(PlayerId player, int index)
        {
            if (!IsWatching(player) || index < 0 || index >= CameraCount)
            {
                return false;
            }

            CameraIndex = index;
            return true;
        }

        /// <summary>A/D: sıradaki/önceki kamera (başa sarar).</summary>
        public bool StepCamera(PlayerId player, int delta)
        {
            if (!IsWatching(player))
            {
                return false;
            }

            CameraIndex = ((CameraIndex + delta) % CameraCount + CameraCount) % CameraCount;
            return true;
        }
    }
}
