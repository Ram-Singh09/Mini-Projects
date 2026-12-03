using System.Buffers;
using System.Buffers.Binary;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;

bool Running = true;
string File_path = "", Mask_file_path ="", Password ="";

while (Running)
{
    Console.WriteLine("Give cmd");

    var Input = Console.ReadLine();

    switch (Input)
    {
        case "pack":
            Console.WriteLine("Give file path");
            File_path = Console.ReadLine();
            Console.WriteLine("Give password");
            Password = Console.ReadLine();
            Console.WriteLine("give mask file path, press to not give mask file");
            Mask_file_path = Console.ReadLine();

            if (Mask_file_path is null || Mask_file_path.Length < 2)
                File_Vault.Lock_File(Password, File_path);
            else
                File_Vault.Lock_File(Password, File_path, Mask_file_path);
            break;

        case "unpack":
            Console.WriteLine("Give file path");
            File_path = Console.ReadLine();
            Console.WriteLine("Give password");
            Password = Console.ReadLine();

            File_Vault.Unlock_File(Password, File_path);

            break;

        case "exit" : Running = false; break;
    }
}

static class File_Vault
{
    // Vars ----------------------------

    // helpers
    public const int Salt_Len = 16, Nonce_Len = 12, Tag_Len = 16,
    Cipher_Size_Len = 4, Meta_Data_Length = Salt_Len + Nonce_Len + Tag_Len + Cipher_Size_Len,
    Key_len = 32, Hash_Itteratons = 600_000, Max_Chunk_Size = 1024 * 1024 * 50; // 50mb

    public static readonly int Encryption_info_size;
    public const string Encrypted_File_Ex = ".bin";

    // Funcs ---------------------------

    static File_Vault()
    {
        unsafe { Encryption_info_size = sizeof(Encryption_Info); }
    }

    // in buffer it stores - Meta data then cipger data
    /// <param name="Data">Must be 48 bytes extra from needed size and put 
    /// Data to encrypt from Start ie index 0, extra 48 bytes in Last</param>
    /// <param name="Data_len">Len of data to encrypt, excluding extra 48 bytes provided</param>
    public static bool Encrypt(in string Password, in ArraySegment<byte> Data, in int Data_len)
    {
        // few checks
        if (Password is null || Password.Length < 1)
        {
            Console.WriteLine("File Vault Encrypttion : Password or Data is null");
            return false;
        }
        if (Data.Count != Data_len + Meta_Data_Length || Data.Count < 1)
        {
            Console.WriteLine("File Vault Encryption : Given data buffer is smaller than needed for encryption");
            return false;
        }

        // some needed data
        var Salt = RandomNumberGenerator.GetBytes(Salt_Len);
        var Nonce = RandomNumberGenerator.GetBytes(Nonce_Len);
        var Key = Rfc2898DeriveBytes.Pbkdf2(Password, Salt, Hash_Itteratons, HashAlgorithmName.SHA256, Key_len);

        // free it in end, Tag, Cipher. order of data
        var Tag_and_Cipher = ArrayPool<byte>.Shared.Rent(Tag_Len + Data_len);

        // give generated key and verifiable tag size 
        using var Encrypter = new AesGcm(Key, Tag_Len);
        Encrypter.Encrypt(
            Nonce,
            Data.AsSpan(0, Data_len),
            Tag_and_Cipher.AsSpan(Tag_Len, Data_len), // cipher area
            Tag_and_Cipher.AsSpan(0, Tag_Len) // tag area
        );

        // Salt, Nonce, Tag, Cipher Size, Cipher, this is the order
        Salt.CopyTo(Data.AsSpan(0, Salt_Len));
        Nonce.CopyTo(Data.AsSpan(Salt_Len, Nonce_Len));
        Tag_and_Cipher.AsSpan(0, Tag_Len).CopyTo(Data.AsSpan(Salt_Len + Nonce_Len, Tag_Len)); // Tag
        BinaryPrimitives.WriteInt32LittleEndian(Data.AsSpan(Salt_Len + Nonce_Len + Tag_Len, Cipher_Size_Len), Data_len); // cipher size
        Tag_and_Cipher.AsSpan(Tag_Len, Data_len).CopyTo(Data.AsSpan(Meta_Data_Length, Data_len)); // Cipher

        // free rented mem
        ArrayPool<byte>.Shared.Return(Tag_and_Cipher);

        return true;
    }

    // gives back decrypted data and stores at offset 0 to len
    // not meant to used directly, read len already and give appropriate segmet
    /// <param name="Data">Decrypted data will be in given array from 0 to len -48</param>
    public static bool Decrypt(in string Password, in ArraySegment<byte> Data)
    {
        // some checks
        if (Password is null || Password.Length < 1)
        {
            Console.WriteLine("File Vault Decryption : Password or Data is null");
            return false;
        }
        if (Data.Count < Meta_Data_Length + 1)
        {
            Console.WriteLine("File Vault Decryption : Data given is too small");
            return false;
        }

        // get key using salt in meta data
        var Key = Rfc2898DeriveBytes.Pbkdf2(Password, Data.AsSpan(0, Salt_Len), Hash_Itteratons, HashAlgorithmName.SHA256, Key_len);

        // len of data
        var Data_len = BinaryPrimitives.ReadInt32LittleEndian(Data.AsSpan(Salt_Len + Nonce_Len + Tag_Len, Cipher_Size_Len)); // cipher size

        // data len stored shall not missmatch
        if (Data_len + Meta_Data_Length > Data.Count)
        {
            Console.WriteLine("File Vault : Data buffer provided for decryption does not hold enough data or holds courrupted data");
            return false;
        }

        try
        {
            // extract data from arr and store final result in end section
            using var Decrypter = new AesGcm(Key, Tag_Len);
            Decrypter.Decrypt(
                Data.AsSpan(Salt_Len, Nonce_Len), // nonce
                Data.AsSpan(Meta_Data_Length, Data_len), // cipher
                Data.AsSpan(Salt_Len + Nonce_Len, Tag_Len), // tag
                Data.AsSpan(Meta_Data_Length, Data_len) // cipher region to store new data
            );
        }
        catch (Exception Ex)
        {
            Console.WriteLine("File Vault : Decryption failed\n" + Ex.Message);
            return false;
        }

        // shift to starting section for convinience
        Data.AsSpan(Meta_Data_Length, Data_len).CopyTo(Data.AsSpan(0, Data_len));

        return true;
    }

    /// <param name="File_path">File you want to encrypt</param>
    /// <param name="Mask_file_path">Which file to use as mask</param>
    /// <returns></returns>
    public static bool Lock_File(in string Password, string File_path, string Mask_file_path = null)
    {
        // few checks
        if (string.IsNullOrEmpty(File_path))
        {
            Console.WriteLine("File Vault : file path provided is null");
            return false;
        }
        if (string.IsNullOrEmpty(Password))
        {
            Console.WriteLine("File Vault : password is null");
            return false;
        }
        if (!File.Exists(File_path))
        {
            Console.WriteLine("File Vault : file does not exists");
            return false;
        }

        // reuse it everywhere
        var File_data = new byte[Max_Chunk_Size + Meta_Data_Length];

        // just for file len/size
        var File_info = new FileInfo(File_path);
        long Encryption_initial_offset = 0; // if using mask file then len of mask file to find encryption data else 0 for standalone file

        // if mask file is to be used then update offset
        if (Mask_file_path is not null && File.Exists(Mask_file_path))
        {
            var Mask_file_info = new FileInfo(Mask_file_path);
            Encryption_initial_offset = Mask_file_info.Length;
        }

        // original extension of file to encrypt
        string File_original_name = Path.GetFileName(File_path);

        // where to write it all
        string Write_path = Encryption_initial_offset < 1
        ? Path.ChangeExtension(File_path, Encrypted_File_Ex)
        : Mask_file_path!;

        // where data will be read from and where to write it
        using var In_stream = new FileStream(File_path, FileMode.Open, FileAccess.Read);
        using var Out_stream = new FileStream(Write_path, FileMode.Append, FileAccess.Write);

        // how long is extension of file
        var File_name_len = Encoding.UTF8.GetByteCount(File_original_name);

        // store it 1st before any other data
        Encoding.UTF8.GetBytes(File_original_name, File_data.AsSpan(0, File_name_len));
        Out_stream.Write(File_data, 0, File_name_len); // header of encryption

        // how many encrypted chunks it contains
        int Chunks_count = (int)(File_info.Length / Max_Chunk_Size);
        Chunks_count = File_info.Length % Max_Chunk_Size != 0 ? Chunks_count + 1 : Chunks_count;

        // how much to read and encrypt, mainly for last chunk being smaller than max chunk size
        int Read_amt = Max_Chunk_Size;

        for (int i = 0; i < Chunks_count; i++)
        {
            // in last itteration it may happen
            if (In_stream.Length - In_stream.Position < Max_Chunk_Size)
                Read_amt = (int)(In_stream.Length - In_stream.Position);

            // get bytes and encrypt
            In_stream.ReadExactly(File_data, 0, Read_amt);
            if (!Encrypt(Password, new(File_data, 0, Read_amt + Meta_Data_Length), Read_amt)) return false;

            // append into file each one block by block
            Out_stream.Write(File_data, 0, Read_amt + Meta_Data_Length);
        }

        // store in end as footer for meta data
        var Encryption_info = new Encryption_Info()
        {
            File_name_len = File_name_len, // how long file name stored as header
            Chunks_count = Chunks_count,
            Initial_offset = Encryption_initial_offset // pre calc that
        };

        // auto relased, stored in stack
        var Encrypt_info_bytes = MemoryMarshal.AsBytes(MemoryMarshal.CreateSpan(ref Encryption_info, 1));

        // footer for knowing how to decrypt
        Out_stream.Write(Encrypt_info_bytes); // footer of encryption

        // confirmation
        Console.WriteLine("Locked and stored file at - " + Write_path);

        return true;
    }

    public static bool Unlock_File(in string Password, string File_path)
    {
        // few checks
        if (string.IsNullOrEmpty(File_path))
        {
            Console.WriteLine("File Vault : file path provided is null");
            return false;
        }
        if (string.IsNullOrEmpty(Password))
        {
            Console.WriteLine("File Vault : password is null");
            return false;
        }
        if (!File.Exists(File_path))
        {
            Console.WriteLine("File Vault : file does not exists");
            return false;
        }

        // reuse as per needs
        var File_data = new byte[Max_Chunk_Size + Meta_Data_Length];

        // where data will be read from
        using var In_stream = new FileStream(File_path, FileMode.Open, FileAccess.Read);

        // move to near end where info was stored and read info to decrypt properly
        In_stream.Position = In_stream.Length - Encryption_info_size;
        In_stream.ReadExactly(File_data, 0, Encryption_info_size);

        // get encryption info bytes to struct
        var Encryption_info = MemoryMarshal.Read<Encryption_Info>(File_data.AsSpan(0, Encryption_info_size));

        // move ptr to start of encryption data ie original file name
        In_stream.Position = Encryption_info.Initial_offset;
        In_stream.ReadExactly(File_data, 0, Encryption_info.File_name_len);

        // extension back to string format
        var File_original_name = Encoding.UTF8.GetString(File_data.AsSpan(0, Encryption_info.File_name_len));

        // open file by creating so decryption can complete without any issue
        using var Out_stream = new FileStream(File_original_name, FileMode.CreateNew, FileAccess.Write);

        // how many encrypted chunks it contains
        int Chunks_count = Encryption_info.Chunks_count;

        // cipher data size
        int Read_amt = 0;

        for (int i = 0; i < Chunks_count; i++)
        {
            // meta data of encrypted chunk
            In_stream.ReadExactly(File_data, 0, Meta_Data_Length);

            // get num to int var, how big chunk is
            Read_amt = BinaryPrimitives.ReadInt32LittleEndian(File_data.AsSpan(Salt_Len + Nonce_Len + Tag_Len, Cipher_Size_Len));

            // now read actual cipher data into buffer end
            In_stream.ReadExactly(File_data, Meta_Data_Length, Read_amt);

            // get actual data of file
            if (!Decrypt(Password, new(File_data, 0, Meta_Data_Length + Read_amt))) return false;

            // append into file each one block by block
            Out_stream.Write(File_data, 0, Read_amt);
        }

        // confirmation
        Console.WriteLine("unlocked and stored where exe runing, file name - " + File_original_name);

        return true;
    }

    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    struct Encryption_Info
    {
        public int File_name_len, // original name of file including extension
        Chunks_count;
        public long Initial_offset; // whether standalone encrypted file then 0 if masked 
        // behind another then len of that mask file
    }
}
