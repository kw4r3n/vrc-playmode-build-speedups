#!/usr/bin/env python3
"""Offline production-code fixtures; optional compilation against installed APIs."""
import argparse, os, subprocess
from pathlib import Path
from xml.sax.saxutils import escape
root = Path(__file__).resolve().parents[1]
p = argparse.ArgumentParser()
p.add_argument('--unity-editor', type=Path)
p.add_argument('--vrchat-base', type=Path)
a = p.parse_args()
if bool(a.unity_editor) != bool(a.vrchat_base): p.error('Supply both API paths or neither')
env = dict(os.environ, DOTNET_CLI_HOME=str(root/'Validation~/.dotnet'), DOTNET_GENERATE_ASPNET_CERTIFICATE='false', DOTNET_NOLOGO='1', DOTNET_SKIP_FIRST_TIME_EXPERIENCE='1')
logs = root/'evidence'; logs.mkdir(exist_ok=True)
def run(name, command):
    result = subprocess.run(command, cwd=root, env=env, capture_output=True, text=True)
    (logs/(name+'.log')).write_text(result.stdout+result.stderr)
    print(name+': '+('PASS' if result.returncode == 0 else 'FAIL'))
    if result.returncode: print(result.stdout+result.stderr); raise SystemExit(result.returncode)
# Offline machines only have the targeting pack of the installed SDK.
tfm = 'net' + subprocess.check_output(['dotnet','--version'], text=True, env=env).strip().split('.')[0] + '.0'
run('review-build', ['dotnet','build','Validation~/ReviewTests.csproj','-p:ReviewTfm='+tfm,'--configfile','Validation~/NuGet.Config','--nologo','-v:q'])
run('review-tests', ['dotnet',f'Validation~/bin/Debug/{tfm}/nadena.dev.ndmf.vrchat.dll'])
if a.unity_editor:
    unity_refs = list((a.unity_editor/'Data/Managed/UnityEngine').glob('*.dll'))
    vrc_refs = [a.vrchat_base/'Runtime/VRCSDK/Plugins'/name for name in ('VRCSDKBase.dll','VRCSDKBase-Editor.dll')]
    if not unity_refs or any(not ref.exists() for ref in vrc_refs): raise SystemExit('Installed API DLLs not found')
    refs = unity_refs + vrc_refs
    xml = '<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><TargetFramework>netstandard2.1</TargetFramework><LangVersion>9.0</LangVersion><EnableDefaultCompileItems>false</EnableDefaultCompileItems></PropertyGroup><ItemGroup><Compile Include="../Editor/*.cs"/>'
    for ref in refs: xml += '<Reference Include="'+escape(ref.stem)+'"><HintPath>'+escape(str(ref.resolve()))+'</HintPath><Private>false</Private></Reference>'
    (root/'Validation~/ApiCompile.csproj').write_text(xml+'</ItemGroup></Project>')
    run('api-compile', ['dotnet','build','Validation~/ApiCompile.csproj','--configfile','Validation~/NuGet.Config','--nologo','-v:q'])
print('Unity/NDMF doubles and API compilation do not prove native Editor/reload behavior.')
