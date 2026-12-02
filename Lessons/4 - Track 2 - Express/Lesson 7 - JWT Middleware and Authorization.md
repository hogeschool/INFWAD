# Lesson 7 - JWT Middleware and Authorization

## Recap
In the previous lesson we learned how to authenticate users by comparing hashed passwords and generating JWT tokens. Our API can now verify **who** the user is. In this lesson, we'll take it a step further by learning how to secure all our endpoints and determine **what** a user is allowed to do. We'll implement proper environment variables for our secret key, create middleware to validate JWTs automatically, and add authorization rules based on user ID and role.

## HTTP Response Status Codes

Before we dive into securing our endpoints, we need to understand HTTP response status codes. Every HTTP response includes a status code that tells the client whether the request was successful and, if not, what kind of error occurred. Using the correct status codes is important because it helps clients (like front-end applications) understand what happened and how to handle it.

Status codes are grouped into categories. The first digit indicates the category. Codes starting with 2 mean success, codes starting with 4 mean the client made an error, and codes starting with 5 mean the server had an error.

### Success Codes (2xx)

**200 OK** is the most common success code. It means the request was successful and the server is returning the requested data. Use this for successful GET requests when retrieving data, or for PUT requests when updating existing data.

**201 Created** is used when a new resource was successfully created. Use this for POST requests that create something new in the database, like creating a new user or product. It's more specific than 200 and tells the client that something new exists now.

**204 No Content** means the request was successful but there's no data to return. This is commonly used for DELETE requests. The resource was deleted successfully, but there's nothing to send back to the client.

### Client Error Codes (4xx)

**400 Bad Request** means the client sent invalid data. Maybe they forgot a required field, sent the wrong data type, or the data doesn't pass validation. Use this when the request doesn't make sense or can't be processed due to client error.

**401 Unauthorized** is used when authentication is required but wasn't provided or failed. Despite the name, it really means "not authenticated" rather than "not authorized". Use this when someone tries to access a protected endpoint without logging in or with an invalid token.

**403 Forbidden** means the user is authenticated (we know who they are) but they don't have permission to do what they're asking. This is about authorization, not authentication. The difference between 401 and 403 is important: 401 means "who are you?", while 403 means "I know who you are, but you can't do that".

**404 Not Found** means the requested resource doesn't exist. Use this when looking up something by ID and it's not in the database, or when the endpoint URL itself doesn't exist.

### Server Error Codes (5xx)

**500 Internal Server Error** means something went wrong on the server that wasn't the client's fault. This could be a database connection failure, an unhandled exception, or a bug in our code. Express will automatically send this status code if an error is thrown and not caught.

**💡 Thought exercise**\
You have an endpoint that updates a user's email address. The user provides an email that's already taken by another user. Which status code should you use: 400, 403, or 409 (Conflict)? What if the user tries to update their email but forgot to include the new email in the request body?

## Environment Variables and .env Files

In the previous lesson we hardcoded our secret key as `"my_temporary_secret_123"`. This is a **terrible** practice! If someone gets access to your codebase (e.g., through GitHub), they can use that secret to forge valid JWTs and impersonate any user. 

The solution? Store sensitive configuration like API keys, database passwords, and JWT secrets in **environment variables**. These are values that exist outside your code and are set differently for each environment (development, testing, production).

### What is a .env file?

A `.env` file is a simple text file containing key-value pairs. It lives in the root of your project and is **never** committed to version control. This way, each developer or server can have their own secrets without exposing them publicly.

Example `.env` file:
```
DATABASE_HOST=localhost
DATABASE_PORT=5432
JWT_SECRET=super_secret_key_that_nobody_knows_98765
```

### Installing dotenv

Node.js doesn't load `.env` files automatically, but there's a popular package called `dotenv` that handles it for us. Open a terminal and install it.

```bash
npm install dotenv
```

### Create your .env file

In the root of your project (next to `package.json`), create a new file called `.env`. Add the following line to it:

```
JWT_SECRET=your_very_long_and_random_secret_key_here_12345
```

Make the secret as random as possible. You can use a password generator for this!

Now open your `.gitignore` file and make sure `.env` is listed there. If it's not, add it on a new line:

```
.env
```

This prevents you from accidentally committing your secrets to Git.

### Loading environment variables

At the very top of your `index.ts`, before any other imports, add this line:

```TS
import 'dotenv/config';
```

This loads all values from your `.env` file into `process.env`. Now you can access your JWT secret anywhere in your code like this:

```TS
const secret = process.env.JWT_SECRET;
```

**💡 Thought exercise**\
What happens if you forget to add `.env` to `.gitignore` and push it to GitHub? Should environment variables be the same on your local machine and on the production server? Why or why not?

### Update the loginUser method

Go back to your `auth.controller.ts` and find where you generate the JWT. We're going to replace the hardcoded secret with our environment variable. Find this part of the code:

```TS
const token = jwt.sign(
    { 
        id: user.id, 
        role: user.role 
    }, 
    "my_temporary_secret_123", 
    { expiresIn: '1h' }
);
```

Replace it with:

```TS
const token = jwt.sign(
    { 
        id: user.id, 
        role: user.role 
    }, 
    process.env.JWT_SECRET as string,
    { expiresIn: '1h' }
);
```

Notice the `as string`? TypeScript doesn't know for sure that `JWT_SECRET` exists, so we tell it to trust us. In production code, you'd want to add validation to make sure the environment variable is actually set.

## JWT Middleware - The Gatekeeper

Currently, we generate a JWT when a user logs in, but we don't do anything with it yet. For every protected endpoint, we want to extract the JWT from the request, verify it's valid (not expired, not tampered with), extract the user information from it, and make that user information available to our controller.

Writing this logic in every single controller would be repetitive and error-prone. This is where **middleware** comes in!

### What is middleware?

Middleware is a function that runs **between** receiving the request and executing the controller. It has access to the `request` and `response` objects and can either pass control to the next function using `next()`, or end the request by sending a response.

Think of it as a checkpoint or gatekeeper. If the JWT is invalid, the middleware sends a `401 Unauthorized` response and the request never reaches the controller. If the JWT is valid, it extracts the user info and passes it along.

### The Authorization header

By convention, JWTs are sent in the `Authorization` header of HTTP requests, using the format:
```
Authorization: Bearer <token>
```

The word "Bearer" indicates we're using a bearer token (as opposed to other authentication schemes). The actual token comes after it.

### Creating the middleware

Create a new folder called `middleware`, create a new file called `auth.middleware.ts`. We'll build this step by step.

First, we need to extend TypeScript's type definitions. By default, the `Request` object doesn't have a `user` property, but we want to add our user info there. This is a very common practice in Express with TypeScript when you add custom properties to the request object. Without this, TypeScript would give us errors when we try to use `req.user`.

Add the imports and type extension:

```TS
import type { Request, Response, NextFunction } from "express";
import jwt from "jsonwebtoken";

// Extend the Express Request type to include user
declare global {
    namespace Express {
        interface Request {
            user?: {
                id: number;
                role: string;
            };
        }
    }
}
```

This tells TypeScript that from now on, `req.user` can exist and will contain an id and role. The `?` makes it optional, since not all requests will have a user (like public endpoints).

Now we can create the actual middleware function. Add this below:

```TS
export function authenticateToken(req: Request, res: Response, next: NextFunction) {
    // Extract the Authorization header
    const authHeader = req.headers['authorization'];
    
    // Extract the token (format: "Bearer TOKEN")
    const token = authHeader && authHeader.split(' ')[1];
    
    // If there's no token, reject the request
    if (!token) {
        return res.status(401).json({ message: "Access token required" });
    }
```

So far we extract the header from the request and split it to get just the token part (everything after "Bearer "). If there's no token at all, we respond with status `401`.

Now add the verification logic:

```TS
    // Verify the token
    jwt.verify(token, process.env.JWT_SECRET as string, (err, decoded) => {
        if (err) {
            return res.status(403).json({ message: "Invalid or expired token" });
        }
        
        // Store the user info in the request object
        req.user = decoded as { id: number; role: string };
        
        // Pass control to the next middleware/controller
        next();
    });
}
```

We use `jwt.verify()` to check if the token is valid. If there's an error (expired, tampered with, or wrong secret), we send `403` (Forbidden). Status `403` means the token exists but is invalid, while `401` means no token was provided. If the token is valid, we store the decoded payload in `req.user` and call `next()` to continue to the controller.

**💡 Thought exercise**\
What's the difference between status code `401` and `403`? What happens if we forget to call `next()` at the end?

## Protecting Endpoints

Now that we have our middleware, we can protect any endpoint by simply adding it to the route definition. Let's protect our products API so only authenticated users can access it. 

Open your `products.routes.ts` file in the `routes/api` folder. At the top, import our new middleware:

```TS
import { authenticateToken } from "../../utils/auth.middleware.js";
```

Now we can add the middleware to our routes. Find your route definitions and update them:

```TS
router.get("/", authenticateToken, getAllProducts);
router.get("/:id", authenticateToken, getProduct);
```

Notice how we insert `authenticateToken` between the path and the controller? Express will now match the route, execute the `authenticateToken` middleware, and if successful, execute the controller.

You can also apply middleware to all routes in a router at once by using `router.use()`:

```TS
// Apply to all routes in this router
router.use(authenticateToken);

router.get("/", getAllProducts);
router.get("/:id", getProduct);
router.post("/", createProduct)
```

👉 **Coding exercise: Seed some users**\
Seed some users into the database just like we did with `products` and `categories`. Seed at least one admin and one regular user. Make sure to use our `hashPassword` method. 


### Testing your protected endpoint

Start your server and test the endpoint. We'll use a `.rest` file to make testing easier. If you don't have one yet, create a file called `auth.rest` in the root of your project.

First, let's test the endpoint without authentication. Add this to your `.rest` file:

```
### Get all products (without token - should fail)
GET http://localhost:3000/api/products
```

Click "Send Request" above the request. You should get a `401` error with the message "Access token required". This is correct, our endpoint is now protected!

Now we need to login first to get a JWT token. Add this login request to your `.rest` file:

```
### Login to get a token
POST http://localhost:3000/api/auth/login
Content-Type: application/json

{
  "email": "your_email@example.com",
  "password": "your_password"
}
```

Send this request and look at the response. You should get a JSON object containing a `token` field. Copy the entire token value (it's a long string of characters).

Now we can make an authenticated request. In `.rest` files, you add headers on separate lines between the URL and the body. Add this request to your file:

```
### Get all products (with token - should succeed)
GET http://localhost:3000/api/products
Authorization: Bearer your_copied_token_goes_here
```

Replace `your_copied_token_goes_here` with the actual token you copied from the login response. Make sure there's a space between "Bearer" and your token. Send this request and you should now get the products list successfully!

**Pro tip:** Having to copy and paste the token every time is annoying. You can use variables in REST files to make this easier:

```
### Login and save token
# @name login
POST http://localhost:3000/api/auth/login
Content-Type: application/json

{
  "email": "admin@example.com",
  "password": "password123"
}

###
@token = {{login.response.body.token}}

### Get all products with saved token
GET http://localhost:3000/api/products
Authorization: Bearer {{token}}
```

The `# @name login` line gives this request a name so we can reference its response. After running the login request, the token is automatically saved to the `@token` variable and can be reused in all following requests!

## Authorization - Role-Based Access

Sometimes authorization isn't about user ID, but about the user's **role**. For example, only admins can delete products, only admins can create new categories, while regular users can view but not modify.

### Creating role-based middleware

Let's create a simple middleware that checks if the user has the admin role. Open your `auth.middleware.ts` file and add this new function below the `authenticateToken` function:

```TS
export function requireAdmin(req: Request, res: Response, next: NextFunction) {
    // First check if user is authenticated
    if (!req.user) {
        return res.status(401).json({ message: "Authentication required" });
    }
    
    // Check if user has admin role
    if (req.user.role !== "admin") {
        return res.status(403).json({ 
            message: "Admin access required" 
        });
    }
    
    next();
}
```

This middleware first checks if the user is authenticated (has `req.user`). Then it checks if their role is "admin". If not, it rejects the request with status `403`. If everything is correct, it calls `next()` to continue to the controller.

### Using role-based middleware

In lesson 5 we already created the funtionality to add a product via the API. We can add the `requireAdmin` middleware to that route, so it only affects that route and not the others in the same router. 

```TS
// All routes in this router need the token authenticated
router.use(authenticateToken)

router.get("/", getAllProducts);
router.get("/:id", getProduct);
// Only the post route requires admin role
router.post("/", requireAdmin, createProduct)

```

👉 **Big coding exercise: User endpoints**\
Properly implement the following endpoints.
Reminder to never return passwords to the client.
`GET /users` - return all users, only an admin can do this.
`GET /users/:id` - return the selected user, only an admin or the selected user can do this
`PUT /users/:id` - update the selected user, only an admin or the selected user can do this


### Middleware chaining
Quick note before we round up. We used `router.use()` earlier to apply middleware to all routes in the router. However, we can also chain middleware directly into the individual routes. This is useful if some routes in your router are public, while others require authentication or specific roles.

```TS
// 1. Public route (anyone can see)
router.get("/info", getAllProducts);

// 2. Authenticated route (must be logged in)
router.get("/products", authenticateToken, getAllProducts);

// 3. Admin only route (must be logged in AND be an admin) - chaining
router.post("/products", authenticateToken, requireAdmin, createProduct);
```
In this way, Express executes the middleware from left to right. For the third route, it first verifies the JWT, then checks the admin role, and only if both pass does it execute the controller.

## Summary

In this lesson we learned how to properly secure our API. We now use environment variables to store sensitive data like JWT secrets in `.env` files. We created JWT middleware to automatically validate tokens and extract user info for every protected route. We implemented user ID authorization so users can only modify their own resources. We added role-based authorization to restrict certain actions to specific roles like admin. 

## Practice Exercises

👉 **Exercise 3: Error handling**\
What happens if `JWT_SECRET` is not set in your `.env` file? Your server will crash when trying to sign or verify tokens. Add a check in your `index.ts` (after the dotenv import) that validates all required environment variables exist before starting the server:

```TS
if (!process.env.JWT_SECRET) {
    console.error("ERROR: JWT_SECRET is not set in .env file");
    process.exit(1);
}
```

## Thought Questions

**💡 Think about these**\
What happens to existing JWTs if you change your `JWT_SECRET`? How would you implement a "remember me" feature that keeps users logged in for 30 days? JWT tokens can't be revoked from the server side. How would you implement logout or ban a user? Should you store JWTs in localStorage, sessionStorage, or cookies? What are the security implications of each?

## Optional: Production Security Enhancements

The authentication and authorization we've implemented form the core of API security. However, production applications typically add several additional layers of protection. These are **optional improvements** beyond the scope of this course, but important to know about for real-world projects. Feel free to apply them to your project, but this is not mandatory.

### Security Headers with Helmet

Web browsers have built-in protections against attacks like XSS (malicious scripts) and clickjacking (embedding your site in iframes). However, these protections only activate when your server sends the right HTTP headers. 

**Helmet.js** is a middleware that automatically sets ~15 security headers for you. Without it, your API is vulnerable to various browser-based attacks.

Install it with:
```bash
npm install helmet
```

Add one line to your `index.ts` (before your routes):
```typescript
import helmet from 'helmet';

app.use(helmet());
```

That's it! Helmet now protects against XSS, clickjacking, MIME-sniffing attacks, and more.

### Rate Limiting

Imagine someone tries to brute-force a user's password by making 100,000 login attempts per second. Or a bot scrapes all your data by requesting every product. Without protection, this is possible!

**express-rate-limit** tracks how many requests each IP address makes and blocks excessive usage:

```bash
npm install express-rate-limit
```

Create the file `ratelimiter.middleware.ts` in your `middleware` folder. Define and export the rate limiters. 

```TS
import rateLimit from 'express-rate-limit';

// General limiter for standard browsing
export const generalLimiter = rateLimit({
  windowMs: 15 * 60 * 1000, // 15 minutes
  max: 100, 
  message: 'Too many requests, please try again later',
  standardHeaders: true, // Return rate limit info in the `RateLimit-*` headers
  legacyHeaders: false, // Disable the `X-RateLimit-*` headers
});

// Strict limiter for sensitive actions (Auth/Login)
export const authLimiter = rateLimit({
  windowMs: 60 * 60 * 1000, // 1 hour
  max: 5, 
  message: 'Too many login attempts, please try again in an hour',
  standardHeaders: true,
  legacyHeaders: false,
});

```

Now import them to your `index.ts` and bind them to the routers. 
```TS
import { generalLimiter, authLimiter } from './middleware/rateLimiter.js';

// ... other imports and setup

// Apply the specific limiters to the specific routers
app.use("/api/products", generalLimiter, productApiRouter);
app.use("/api/auth", authLimiter, authApiRouter);

// ... app.listen()
```



### Better Logging with Morgan

Right now we log requests with a custom middleware that uses `console.log()`. This works for learning, but production applications use **Morgan** for structured, detailed logging:

```bash
npm install morgan
npm install @types/morgan --save-dev
```

In your `index.ts`, find and remove this custom logging middleware:
```typescript
// REMOVE THIS:
app.use((req: Request, res: Response, next: NextFunction) => {
    console.log(`Request: ${req.method} ${req.url}`);
    next();
});
```

Replace it with Morgan:
```typescript
import morgan from 'morgan';

app.use(morgan('combined')); // Apache-style format
```

Morgan logs include timestamps, status codes, response times, and user agents - essential for debugging production issues. The output looks like:
```
::1 - - [08/Jan/2026:14:23:45 +0000] "GET /api/products HTTP/1.1" 200 1234
```
This shows: IP address, timestamp, HTTP method, path, status code, and response size - much more useful than our simple console.log!

