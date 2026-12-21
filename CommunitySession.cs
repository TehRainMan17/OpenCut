using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

partial class Studio {
    // One protected credential per HTTPS origin and Windows user. Never store a password.
    sealed class SessionStore {
        readonly byte[] origin;
        readonly string path;
        internal SessionStore(Uri host,string? directory=null){
            origin=Encoding.UTF8.GetBytes(host.GetLeftPart(UriPartial.Authority));
            directory??=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"OpenCut","Sessions");
            path=Path.Combine(directory,Convert.ToHexString(SHA256.HashData(origin))+".bin");
        }

        internal Login? Restore(){
            try{
                if(!File.Exists(path)||new FileInfo(path).Length>16384)return null;
                var data=ProtectedData.Unprotect(File.ReadAllBytes(path),origin,DataProtectionScope.CurrentUser);
                var saved=JsonSerializer.Deserialize<Login>(data);
                if(saved?.token!=null && Regex.IsMatch(saved.token,@"\A[A-Za-z0-9_-]{43}\z") &&
                   saved.expires>DateTimeOffset.UtcNow.ToUnixTimeSeconds())return saved;
                Forget();
            }catch(Exception e)when(e is IOException or UnauthorizedAccessException or CryptographicException or JsonException){}
            return null;
        }

        internal bool Save(Login login){
            if(login.expires<=DateTimeOffset.UtcNow.ToUnixTimeSeconds())return false;
            var temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
            try{
                var data=ProtectedData.Protect(JsonSerializer.SerializeToUtf8Bytes(login),origin,DataProtectionScope.CurrentUser);
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                File.WriteAllBytes(temp,data);
                File.Move(temp,path,true);
                return true;
            }catch(Exception e)when(e is IOException or UnauthorizedAccessException or CryptographicException){return false;}
            finally{
                try{File.Delete(temp);}catch(Exception e)when(e is IOException or UnauthorizedAccessException){}
            }
        }

        internal bool Forget(){
            try{File.Delete(path);return true;}
            catch(Exception e)when(e is IOException or UnauthorizedAccessException){return false;}
        }
    }
}
