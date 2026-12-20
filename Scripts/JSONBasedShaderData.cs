using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.Graphics.Shaders;
using Terraria.ModLoader;
using static ELITEShaderTool.TestSystem;

namespace ELITEShaderTool.Scripts
{
    public class JSONBasedShaderData : MiscShaderData
    {
        public JSONShaderParameters jsonFile;
        public LiveShaderData inputShaderData;
        public SamplerState samplerState;
        public Dictionary<string, StoredTexture> storedTextures;
        public float timeOnStart;


        public JSONBasedShaderData(LiveShaderData liveShaderData, JSONShaderParameters jsonFile) : base(liveShaderData.tangibleEffect, liveShaderData.passName)
        {
            inputShaderData = liveShaderData;
            samplerState = SamplerState.LinearWrap;
            this.jsonFile = jsonFile;
            timeOnStart = Main.GlobalTimeWrappedHourly;
            Apply();
        }

        public static JSONShaderParameters DeserializeJSONFile(string path)
        {
            if(!File.Exists(path)){return null;}

            var jsonString = File.ReadAllText(path);
            var deserialized = JsonSerializer.Deserialize<JSONShaderParameters>(jsonString);

            // foreach (string key in deserialized.TextureParams.Keys)
            // {
            //     if(key == "_screen")
            //     {
            //         deserialized.IsScreenShader = true;
            //         break;
            //     }
            // }
            return deserialized;
        }
        

        public override void Apply(DrawData? drawData = null)
        {
            ELITEShaderTool.Instance.MainSystem.LiftShaderDataBlockade();
            
            if(jsonFile.FloatParams != null)
            {
                // Floats
                foreach (string key in jsonFile.FloatParams.Keys)
                {
                    base.Shader.Parameters[key]?.SetValue(jsonFile.FloatParams[key]);
                }
                
            }

            if(jsonFile.IntParams != null)
            {
                // Ints
                foreach (string key in jsonFile.IntParams.Keys)
                {
                    base.Shader.Parameters[key]?.SetValue(jsonFile.IntParams[key]);
                }

            }
            if(jsonFile.BoolParams != null)
            {
                // bools
                foreach (string key in jsonFile.BoolParams.Keys)
                {
                    base.Shader.Parameters[key]?.SetValue(jsonFile.BoolParams[key]);
                }
            }

            if(jsonFile.VectorParams != null)
            {
                // vectors
                foreach (string key in jsonFile.VectorParams.Keys)
                {
                    SetVectorParameterFromSerialized(jsonFile.VectorParams[key], key);
                }
            }


            if(jsonFile.TextureParams != null)
            {
                // Textures
                bool storedTexturesExists = storedTextures != null;
                if (!storedTexturesExists){ storedTextures = new(); }

                foreach (string key in jsonFile.TextureParams.Keys)
                {
                    if(!storedTexturesExists || storedTextures[key] == null) {
                        TextureSerialize serialize = jsonFile.TextureParams[key]; 
                        SetTextureFromPath(serialize.FileName, key, serialize.Buffer);
                    }
                    else
                    {
                        SetTextureFromStored(key);
                    }
                }

            }

            base.Apply(drawData);
            base.Shader.Parameters["uTime"]?.SetValue(Main.GlobalTimeWrappedHourly - (ToolConfig.Instance.restartTimeOnLoad ? timeOnStart : 0));
            // vector lists
            // foreach (string key in jsonFile.vectorListParams.Keys)
            // {
            //     SetVectorParameterFromSerialized(jsonFile.vectorParams[key], key);
            // }
        }

        public void SetTextureFromPath(string texturePath, string parameter, int buffer){
            if(!File.Exists($@"{inputShaderData.textureDirectory}\{texturePath}"))
            {
                // Screen texture support
                // if (texturePath == "_screen")
                // {
                //     Texture2D texture = Main.screenTarget;
                //     Main.graphics.GraphicsDevice.Textures[buffer] = texture;
                //     Main.graphics.GraphicsDevice.SamplerStates[buffer] = samplerState;

                //     base.Shader.Parameters[parameter+"Size"]?.SetValue(new Vector2(texture.Width, texture.Height));
                //     // storedTextures[parameter] = new StoredTexture(texture, buffer);
                //     return;
                // }
                // else
                // {
                    Main.NewText($"Warning: {texturePath} does not exist in {ToolConfig.Instance.TextureSubdirectorySuffix} folder. fix '{parameter}' parameter in the .json to fix");
                    ELITEShaderTool.Instance.MainSystem.BlockadeRendering();
                    return;
                // }
            }

            using(var stream = System.IO.File.OpenRead($@"{inputShaderData.textureDirectory}\{texturePath}")){
                Texture2D texture = Texture2D.FromStream(Main.graphics.GraphicsDevice, stream);
                if(texture != null)
                {
                    Main.graphics.GraphicsDevice.Textures[buffer] = texture;
                    Main.graphics.GraphicsDevice.SamplerStates[buffer] = samplerState;

                    base.Shader.Parameters[parameter+"Size"]?.SetValue(new Vector2(texture.Width, texture.Height));
                    storedTextures[parameter] = new StoredTexture(texture, buffer);
                }
            }
        }
        public void SetTextureFromStored(string parameter){
                
                StoredTexture storedTexture = storedTextures[parameter];
                Texture2D texture = storedTexture.Texture;
                int buffer = storedTexture.Buffer;
                
                if(texture != null)
                {
                    Main.graphics.GraphicsDevice.Textures[buffer] = texture;
                    Main.graphics.GraphicsDevice.SamplerStates[buffer] = samplerState;

                    base.Shader.Parameters[parameter+"Size"]?.SetValue(new Vector2(texture.Width, texture.Height));
                }
        }

        public void SetVectorParameterFromSerialized(VectorSerialize vectorSerialize, string key)
        {
                float r = vectorSerialize.R;
                float g = vectorSerialize.G;
                float b = vectorSerialize.B;
                float a = vectorSerialize.A;
                int length = vectorSerialize.Length;

                switch (length)
                {   
                    case 2:
                        base.Shader.Parameters[key]?.SetValue(new Vector2(r, g));
                        break;
                    case 3:
                        base.Shader.Parameters[key]?.SetValue(new Vector3(r, g, b));
                        break;
                    default: // treats as vector 4
                        base.Shader.Parameters[key]?.SetValue(new Vector4(r, g, b, a));
                        break;
                }
        }
    }

    public class JSONShaderParameters
    {
        public Dictionary<string, TextureSerialize>? TextureParams {get; set;} // Parameter name key, Path value
        public Dictionary<string, float>? FloatParams {get; set;}
        public Dictionary<string, int>? IntParams {get; set;}
        public Dictionary<string, VectorSerialize>? VectorParams {get; set;}
        // public Dictionary<string, VectorSerialize[]> vectorListParams {get; set;}
        public Dictionary<string, bool>? BoolParams {get; set;}
        public bool IsScreenShader {get; set;}
    }

    public class TextureSerialize
    {   
        public string FileName {get; set;}
        public int Buffer {get; set;}
    }

    public class StoredTexture
    {
        public Texture2D Texture {get; set;}
        public int Buffer {get; set;}
        public StoredTexture(Texture2D texture, int buffer)
        {
            Texture = texture;
            Buffer = buffer;
        }
    }

    public class VectorSerialize
    {
        public int Length {get; set;}
        public float R {get; set;}
        public float G {get; set;}
        public float B {get; set;}
        public float A {get; set;}
    }
}