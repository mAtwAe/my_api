# my_api

A minimal ASP.NET Core (.NET 10) API that runs locally with `dotnet run` and on AWS Lambda behind an API Gateway HTTP API.

## Endpoints

| Method | Path | Returns |
|---|---|---|
| GET | `/` | `my_api is running` |
| GET | `/api/health` | `{ status, environment, timeUtc }` |
| GET | `/api/hello?name=Ali` | `{ message: "Hello, Ali!" }` |

## Run locally

```powershell
dotnet run --launch-profile http
```

Open http://localhost:5020/api/health

## CORS

Browsers only let the sites listed under `AllowedOrigins` in `appsettings.json` call the API.
In Development, any `http://localhost:<port>` is also allowed, so `flutter run -d edge` works.
Add new frontend URLs (e.g. a custom domain) to `AllowedOrigins`.

## Deploy to AWS Lambda

One-time setup:

```powershell
winget install -e --id Amazon.AWSCLI      # then restart the terminal
aws login                                 # or: aws configure
dotnet tool install -g Amazon.Lambda.Tools
aws s3 mb s3://<unique-bucket-name> --region ap-southeast-1   # stores the upload package
```

Deploy (creates/updates the CloudFormation stack `my-api`):

```powershell
dotnet lambda deploy-serverless --s3-bucket <unique-bucket-name>
```

The output prints `ApiURL`, e.g. `https://abc123.execute-api.ap-southeast-1.amazonaws.com/`.
Test it: `<ApiURL>api/health`

Settings used by the deploy are in `aws-lambda-tools-defaults.json` (region, stack name)
and `serverless.template` (Lambda function, HTTP API, 7-day log retention).

## Remove everything

```powershell
dotnet lambda delete-serverless my-api
```
