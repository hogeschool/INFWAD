## Integration I — Auth and Reads
---
## Setup Check

Before starting, make sure both applications run:

1. **Backend** — `npm run dev` in your Express project folder. Confirm `http://localhost:3000` responds.
2. **Frontend** — `npm run dev` in your Vue project folder. Confirm `http://localhost:5173` loads.

Use the `auth.rest` file in your backend code to test if API is working fine by doing a login and then requesting all products (with the JWT token).

This should return an array of products from your database.

👉 **Checkpoint:** Both servers running, login returns a token, products endpoint works with that token.

---

## Part 1: From FakeStore to Your Backend

Until now, your Vue app fetched products from FakeStoreAPI — a public API you don't control. That changes today.

**Old flow:**
```
Vue app  →  FakeStoreAPI  →  Hardcoded products
```

**New flow:**
```
Vue app  →  Your Express API  →  Your database
```

The big difference: your API requires **authentication**. Every request needs a valid JWT token in the `Authorization` header:

```
Authorization: Bearer eyJhbGciOiJIUzI1NiIs...
```

Without it, the server returns `401 Unauthorized`.

You already learned about JWTs in the Express lessons. Quick refresher: a JWT has three Base64-encoded parts separated by dots. The middle part (payload) contains your user ID and role. The server signs it so nobody can tamper with it.

---

## Part 2: The useAuth Composable

Before building a login page, you need somewhere to manage authentication state. Create the composable first, the login page will use it.

### Create the file

Create `src/composables/useAuth.ts`.

### Token state

Start with reactive state for the token. The token should survive page refreshes, so read it from `localStorage` on startup:

```ts
import { ref, computed } from 'vue'

const token = ref(localStorage.getItem('auth_token') || '')
const userRole = ref(localStorage.getItem('user_role') || '')
```

These are declared **outside** the function so they're shared across all components that use this composable. This pattern should be familiar from your other composables.

### The composable function

Start the exported function with two computed properties:

```ts
export function useAuth() {
  const isLoggedIn = computed(() => !!token.value)
  const isAdmin = computed(() => userRole.value === 'admin')
```

### Login

The `login` function sends credentials to the backend and stores the token and role from the response:

```ts
  async function login(email: string, password: string) {
    const response = await fetch('http://localhost:3000/api/auth/login', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ email, password }),
    })

    if (!response.ok) {
      throw new Error('Invalid email or password')
    }

    const data = await response.json()

    token.value = data.token
    userRole.value = data.user.role
    localStorage.setItem('auth_token', data.token)
    localStorage.setItem('user_role', data.user.role)
  }
```

The backend returns `{ token, user: { id, name, email, role } }`, so we can read the role from `data.user.role` directly.

Finally we need a logout function. That clears the variables and removes them from the LocalStorage. Then we return the variables and functions we made, so we can import them in our components.

```ts

  function logout() {
    token.value = ''
    userRole.value = ''
    localStorage.removeItem('auth_token')
    localStorage.removeItem('user_role')
  }

  return { token, isLoggedIn, isAdmin, login, logout }
}
```



👉 **Exercise 1:** Put all the pieces together into a complete `useAuth.ts` file. Make sure the state variables are **outside** the function, and everything else is **inside**. Review your file structure before moving on.

---

## Part 3: Login Page

Now that the composables exist, build the page that uses them.

### Create the page

Create `src/pages/LoginPage.vue`.

👉 **Exercise 2:** Build the login page yourself. If you get stuck, review how you built forms and API call in earlier Vue lessons. The pattern is the same, just with an async function. Here's what it needs:

**Script section:**
- Import `ref` from Vue, `useRouter` from vue-router, and `useAuth`
- Get the `login` function from `useAuth()`
- Create refs for `email`, `password`, `error` (strings) and `loading` (boolean)
- Write a `handleLogin` function that:
  - Sets `loading` to true and clears the error
  - Calls `login(email, password)` in a try/catch
  - On success, redirects to `/products` using `router.push`
  - On error, sets the error message
  - Sets `loading` back to false in a `finally` block

**Template:**
- A `<form>` with `@submit.prevent="handleLogin"`
- Two labeled inputs using `v-model` (email and password)
- A submit button that shows "Log-in" and is `:disabled` during loading
- An error paragraph that only shows when there's an error (use `v-if`)


### Add the route

Open `src/router/index.ts`. Import `LoginPage` and add a route:

```ts
{ path: '/login', component: LoginPage },
```

### Add the nav link

Open `src/App.vue` and add a `RouterLink` to `/login` in your navigation.

### Test it

1. Navigate to `/login`
2. Enter the login creds and submit
3. Open DevTools → Network → find the POST to `/api/auth/login`
4. You should see a token in the response
5. After login, you should be redirected to `/products`

👉 **Checkpoint:** Login page works, token appears in the Network response, redirect happens after login.


## Part 4: Products from the Backend

Your `useProducts` composable currently fetches from FakeStoreAPI. Time to switch to your own backend. Besides only requesting the products from the API like we do now, we can also implement the full CRUD functionality with our own backend API.

This means that there will be several places in our code in which an API call will be made. We could use the `fetch()` and handle the results at each of these places. But it is more common to create a 'wrapper' around it, this ensures that every outgoing request automatically handles authentication, base URLs, and error management. Making your code smaller, more readable and easier to debug. 

### Create the wrapper
In our wrapper we'll create one method called `request`. This method will call the API and respond. Now there's one challenge, TypeScript wants us to define the return type of this method. The return type will be different depending on the endpoint. We can use *generics* like we have seen previous year in C#. Let's take a look at the skeleton for this method.

```TS
 async function request<T>(endpoint: string) : Promise<T>{
  ...
 }
```

Great. We want to use this method for the full CRUD functionality. Meaning the fetch could have different `method`s (GET, POST, DELETE etc.. ) and a different `body` depending on that. We need to adjust our method to take in these options. TypeScript can help us a bit as it has a built-in type for these options, called `RequestInit`. Let's add it and make it optional by giving it a default empty value.

```TS
 async function request<T>(endpoint: string, options: RequestInit = {} ) : Promise<T>{
  ...
 }
```

Alright, now we understand what our goal is we can build it. Lets create `src/composables/useAPI.ts` and set up the skeleton.
```TS
const API_BASE = 'http://localhost:3000'

export function useAPI() {

    async function request<T>(endpoint: string, options: RequestInit = {}): Promise<T> {
        // fetch it!
        // handle errors
        // return result
    }

    return { request }
}


```

The first step in our method is to fetch the actual endpoint. For this we need the *headers* of the fetch request set up correctly, containing our optional `options` parameter and set the type to JSON. Add this to your method.

If we are logged in and there is a JWT token available we need to add this to the header as well. Import the useAuth composable and add the token (if there is any). To set up proper headers for an API call, `Node` has a built-in Headers object.

```TS
import { useAuth } from './useAuth'
```

```TS
    // Inside your useAPI() function
    const { token } = useAuth()

    async function request<T>(endpoint: string, options: RequestInit = {}): Promise<T> {
      const headers = new Headers(options.headers)
      // If you're gonna upload images later, you'll need to adjust this
      headers.set('Content-Type', 'application/json')

      if (token) {
        headers.set('Authorization', `Bearer ${token.value}`)
      }
    }


```

Now we can fetch the endpoint, pass in the other options and the header.

```TS
    async function request<T>(endpoint: string, options: RequestInit = {}): Promise<T> {
      // previous code of header setup

      const response = await fetch(`${API_BASE}${endpoint}`, {
        ...options,
        headers,
      })

    }

```

If the fetch returns a `401` status the user is not logged-in or the token has expired. Let's handle that. Reset his tokens (using the logout method from useAuth) and send him to the login page (using the Vue Router).


```TS
import { useRouter } from 'vue-router' // Import the router
import { useAuth } from './useAuth'

export function useAPI() {
    const { token, logout } = useAuth() // add logout
    const router = useRouter() // Initialize the router

    async function request<T>(endpoint: string, options: RequestInit = {}): Promise<T> {
        // previous code

        if (response.status === 401) {
            logout()
            router.push('/login') // Smooth transition to login
            throw new Error('Session expired') // stop executing and log the error
        }
        // ... upcoming code
    }

    return { request }
}


```

The fetch can return more error status. We could create seperate handlers for each, but for new let's combine all remaining errors into one handler. Add it to your method (after the 401 handler). Did you create a custom 404 page during the front-end lessons? Feel free to add a 404 handler and `router.push()` the user there. 

```TS
if (!response.ok) {
  throw new Error(`Server responded with status: ${response.status}`);
}

// DELETE returns 204 without a JSON response. No need to parse that.
if (response.status === 204) {
    return undefined as T
}
```

All errors handled, parse the JSON and return it. Our wrapper is done!
```TS
return response.json();
```

Thought exercise!? What happens if the returned JSON value doesn't fit our type T?


**Why a separate composable?**

- `useAuth` handles login and logout — it doesn't know about general API calls.
- `useAPI` handles HTTP requests — it uses `useAuth` for the token.
- `useProducts` (next step) handles product logic — it uses `useAPI` for requests.

Each composable has one job. Seperation of concerns!



---


### Update our Product composable

Open `src/composables/useProducts.ts`. Import `useAPI` at the top:

```ts
import { useAPI } from './useAPI'
```

Inside the composable function, get the request method:

```ts
const { request } = useAPI()
```

Replace the body of your `fetchProducts` function. Instead of calling `fetch('https://fakestoreapi.com/...')`, use:

```ts
products.value = await request<Product[]>('/api/products')
```

The rest of your error handling and loading logic stays the same. Remove the `FakeStoreProduct` interface and any mapping code, your backend already returns products in the shape you need.

### Update the Product interface

Your backend returns products with this shape:

```ts
{
  id: number
  name: string          // was "title" in FakeStoreAPI
  description: string
  price: number
  category: { id: number, name: string }
}
```

👉 **Exercise:** Update your `Product` interface to match the backend response. Then check your components; some components might be missing the `description` or `category` from Product. We can easily solve the errors by making these properties optional in our interface.

### Test it

1. Make sure you're logged in (check DevTools → Application → Local Storage for `auth_token`)
2. Navigate to `/products`
3. Open DevTools → Network → find the GET to `/api/products`
4. Verify the `Authorization` header is present in the request
5. Products should load from your database

👉 **Checkpoint:** Products load from the backend. The Authorization header is sent automatically.

---

## Part 5: Navigation Polish

### Conditional login/logout

The nav should show "Login" when logged out and "Logout" when logged in.

Open `src/App.vue`. Import `useAuth` and get `isLoggedIn` and `logout`:

```ts
const { isLoggedIn, logout } = useAuth()
```

In the template, replace the static Login link:

```vue
<RouterLink v-if="!isLoggedIn" to="/login">Login</RouterLink>
<a v-else href="#" @click.prevent="logout">Logout</a>
```

### Test the full flow

👉 **Exercise 4:** Verify the complete auth cycle:

1. When logged out, the nav shows "Login"
2. Log in, the nav switches to "Logout"
3. Click "Logout", token is cleared, nav shows "Login" again
4. Try visiting `/products` while logged out, you should be redirected to `/login` (the 401 handling in `useAPI` does this automatically)
5. Log in again, refresh the page, you should stay logged in (token persists in `localStorage`)

We notice an issue happening here. Notice the behavior when you click 'logout': the UI updates (the button switches to 'Login'), but the user stays on the same page. This is because logout() in our useAuth() does not redirect the user. It shouldn't! Why? Seperation of concern, an composable is ment to handle data and state. Getting the composable to handle UI concerns (redirecting) would not be considered *best practice*. It makes your code harder to test and reuse. There are a few ways to fix this. The easiest would be to implement a `watcher` in App.vue on `isLoggedIn` to redirect (router.push) to the login page whenever that changes to `false`. Go ahead and implement this yourself, we have dealt with watchers in our front-end lessons earlier. 


👉 **Checkpoint:** The full auth flow works: login → view products → logout → redirect to login.

---

## Summary

You connected your Vue frontend to your Express backend:

- **useAuth** manages login, logout, token storage, and role tracking
- **useAPI** provides a shared `request` function that adds auth headers and handles 401 responses
- **useProducts** now fetches real data through `useAPI` instead of FakeStoreAPI
- **LoginPage** collects credentials and calls `useAuth.login()`

Each composable has a single responsibility, and dependencies flow one way: pages → domain composables → `useAPI` → `useAuth`.

---

## Thought Questions

- Why store the token in `localStorage` instead of a regular JavaScript variable?
- What happens if someone copies your token from DevTools and uses it from another computer?
- Why does `useAuth` use raw `fetch` for login instead of going through `useAPI`?
- Why return the role in the login response instead of making the frontend decode the JWT?

- Why does the backend check the token on every request instead of just at login time?

- If the frontend stores the token in localStorage, couldn't a malicious website read it? (Hint: think about CORS and domain restrictions.)

- What would happen if you forgot to include the Authorization header on a product request?

---

## Next Lesson

In the next lesson, you'll add the ability to create, edit, and delete products through your backend. You'll also learn how different user roles (admin vs regular user) affect what you're allowed to do.
