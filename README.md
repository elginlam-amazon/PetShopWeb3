# PetShop ASP.NET Core web application
<h3>ASP.NET Core 10 MVC web app using MSSQL, bootstrap, EF Core, identity and docker</h3>

<p align="center">
  <img width="600"  src="https://user-images.githubusercontent.com/110489710/209929509-3ed325ce-c8b4-40f4-a2f7-a2f7ad0ff727.png">
</p>

<h3>Docker instructions</h3>
pulling images to your local machine:

```javascript
  $ docker pull yarins2000/petshopapp:1.0
  $ docker pull yarins2000/petshopdb:1.0
```

running the containers of these images (the app reads its connection string and admin password from these variables):

```javascript
  $ export PETSHOP_DB_CONNECTION="Server=tcp:db,1433;Initial Catalog=PetShop;User ID=sa;Password=<db password>;Encrypt=True;TrustServerCertificate=True"
  $ export PETSHOP_ADMIN_PASSWORD="<admin password>"
  $ docker-compose up -d
```
then, open a browser and write in the URL: localhost:3000

<h3>About the web app</h3>
This is a pet shop web when you can view the animals, add comments and filter them by their category.
You can also register to the website and this provides you an access to add, edit and delete an animal.
If you are an admin, you can also edit the registrated users and add/edit/delete their roles(e.g admin).

for login as an admin, a default admin user is created on startup:
email: admin@admin.com (setting `AdminUser:Email`)
password: the value of the `AdminUser:Password` setting. Locally, set it with
`dotnet user-secrets set "AdminUser:Password" "<password>" --project PetShopWeb`.
If it is not set, no admin user is created.

<h3>Tests</h3>

```javascript
  $ dotnet test PetShopWeb.sln
```
