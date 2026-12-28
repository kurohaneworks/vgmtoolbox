using System;

namespace VGMToolbox.format.auditing
{
    // Keep copy logic separate from the XSD-generated model. Strings and enums
    // can be shared, but arrays and their mutable elements belong to the copy.
    public partial class datafile
    {
        public datafile DeepCopy()
        {
            var copy = (datafile)MemberwiseClone();
            if (headerField != null) copy.headerField = headerField.DeepCopy();
            if (gameField != null)
                copy.gameField = Array.ConvertAll(gameField, g => g == null ? null : g.DeepCopy());
            return copy;
        }
    }

    public partial class header
    {
        internal header DeepCopy()
        {
            var copy = (header)MemberwiseClone();
            if (clrmameproField != null) copy.clrmameproField = clrmameproField.DeepCopy();
            if (romcenterField != null) copy.romcenterField = romcenterField.DeepCopy();
            return copy;
        }
    }

    public partial class game
    {
        public game DeepCopy()
        {
            var copy = (game)MemberwiseClone();
            if (commentField != null) copy.commentField = (string[])commentField.Clone();
            copy.releaseField = CopyItems(releaseField, item => item.DeepCopy());
            copy.biossetField = CopyItems(biossetField, item => item.DeepCopy());
            copy.romField = CopyItems(romField, item => item.DeepCopy());
            copy.diskField = CopyItems(diskField, item => item.DeepCopy());
            copy.sampleField = CopyItems(sampleField, item => item.DeepCopy());
            copy.archiveField = CopyItems(archiveField, item => item.DeepCopy());
            return copy;
        }

        private static T[] CopyItems<T>(T[] items, Converter<T, T> clone) where T : class
        {
            return items == null ? null : Array.ConvertAll(items, item => item == null ? null : clone(item));
        }
    }

    public partial class rom
    {
        public rom DeepCopy() { return (rom)MemberwiseClone(); }
    }

    public partial class disk
    {
        public disk DeepCopy() { return (disk)MemberwiseClone(); }
    }

    public partial class release
    {
        internal release DeepCopy() { return (release)MemberwiseClone(); }
    }

    public partial class biosset
    {
        internal biosset DeepCopy() { return (biosset)MemberwiseClone(); }
    }

    public partial class sample
    {
        internal sample DeepCopy() { return (sample)MemberwiseClone(); }
    }

    public partial class archive
    {
        internal archive DeepCopy() { return (archive)MemberwiseClone(); }
    }

    public partial class clrmamepro
    {
        internal clrmamepro DeepCopy() { return (clrmamepro)MemberwiseClone(); }
    }

    public partial class romcenter
    {
        internal romcenter DeepCopy() { return (romcenter)MemberwiseClone(); }
    }
}
