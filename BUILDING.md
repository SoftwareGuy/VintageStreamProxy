## Building VinageStreamProxy

### Prep Work

Ensure you have NET SDK 8.0 and ASP.NET Runtime 8.0 installed on your target machine. You may need to reference the Microsoft documentation for instructions for your distro. 

On Arch Linux, Manjaro, CachyOS and related distros, install `dotnet-sdk-8.0` and `aspnet-runtime-8.0`. Other distros, your mileage may vary.

## Build

1. Git clone this repository to somewhere. For example, if your username is "user":

```
cd /home/user
git clone https://github.com/SoftwareGuy/VintageStreamProxy
(watch as git go brrrr)
```

2. Change directory and run dotnet build.The build process should then complete after a little bit of waiting:

```
# Assuming you're in /home/user at the moment
cd VintageStreamProxy
dotnet build -c Release
(watch as the dotnet build process go brrrr)
```

Clapping emoji.

3. If you check the output directory, which should be `bin/Release/net8.0`, you should see the executable in there.

### It's too hard!

Then download a release and use that instead.

## What next?

Go back to the [[README.md]](readme) and continue from the "Running" subsection.
