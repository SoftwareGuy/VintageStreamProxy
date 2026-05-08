## Building VinageStreamProxy

### Prep Work

Ensure you have NET SDK 8.0 and ASP.NET Runtime 8.0 installed on your target machine. You may need to reference the Microsoft documentation for instructions for your distro. 

On Arch Linux, Manjaro, CachyOS and related distros, install `dotnet-sdk-8.0` and `aspnet-runtime-8.0`. Other distros, your mileage may vary.

## Build

1. Make sure you have the NET 8.0 SDK and ASP 8.0 runtime installed for your Linux platform. Please consult Microsoft's documentation or see if there's packages available.

2. Git clone this repository to somewhere. For example, if your username is "user":

```
cd /home/user
git clone https://github.com/SoftwareGuy/VintageStreamProxy
(git go brrrr)
```

3. Change directory and run dotnet build.The build process should then complete after a little bit of waiting:

```
# Assuming you're in /home/user at the moment
cd VintageStreamProxy
dotnet build
(dotnet build process go brrrr)
```

4. If you check the output directory, which should be `bin/Debug/net8.0`, you should see the executable in there.
5. Too hard? Then download a release and use that instead.

## What next?

Go back to the readme and continue from the "Running" subsection.


