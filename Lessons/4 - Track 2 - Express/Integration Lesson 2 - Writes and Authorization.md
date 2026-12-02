## Integration II — Writes and Authorization

**Duration:** 2 hours  
**Prerequisites:** Previous lesson completed (login works, products load from backend)  
**Learning Goal:** Create and delete products through the API. Show different UI based on user role.

---

## Setup Check

Verify the write endpoints work using your REST client.

### Test POST

Log in as admin and create a product:

```
POST http://localhost:3000/api/products
Authorization: Bearer <your-admin-token>
Content-Type: application/json

{
  "name": "Test Product",
  "description": "Just testing",
  "price": 9.99,
  "categoryId": 1
}
```

You should get `201 Created` with the new product in the response.

### Test DELETE

Delete the product you just created (use the `id` from the response above):

```
DELETE http://localhost:3000/api/products/<id>
Authorization: Bearer <your-admin-token>
```

You should get `204 No Content`.

## Part 1: Create Products

We already have a `addProduct` method in our `useProducts` composable. 
Time to adjust this method to start using the API from our backend. 

What shoud we do?
1. Update the params to receive a name, price and description
2. Send a API call using our request method, with:
3. Adjust the method to POST
4. Set the body to `JSON.stringify({ name, price, description, categoryId: 1 }),`
5. As the API call answers with the created product we can add that to our products list. 
6. Don't forget to try/catch everything as the API call may fail. 

```ts
  async function addProduct(name: string, price: number, description: string) {
    if (loading.value) return

    loading.value = true
    error.value = null

    try {
      
      const created = await request<Product>('/api/products', {
        method: 'POST',
        body: JSON.stringify({ name, price, description, categoryId: 1 }),
      })
      // We'll remove the local products later
      products.value.push(created)

    } catch (err) {
      error.value = err instanceof Error ? err.message : 'An unknown error occurred'
    } finally {
      loading.value = false
    }       
  }

```

We hardcode `categoryId: 1` for now. You could add a category dropdown later. Our ProductManagementPage already includes loading and error handling for the `initProducts` method. Perfect. That same code will work for the delete code as it comes from the same `ref<>` in the composable.

---

## Part 2: Update the Product Form

Your `ProductForm` component currently emits form data to its parent page. Keep that pattern, components handle UI, pages handle logic. Add a `description` input and pass it with the emit as well. Adjust the handler method in `ProductManagementPage` to receive it the description, make it `async` and call with `await` to our `addProduct`. 

### Test it

1. Log in as admin
2. Fill in the form and submit
3. The new product should appear in the list
4. Refresh the page — it's still there (it's in the database now)
5. Check DevTools → Network → look at the POST request and response

👉 **Checkpoint:** Creating products works and persists after refresh.

---

## Part 3: Delete Products

Using the steps from above to get addProduct working. You can now make all needed changes to get the delete functionality working as well.

A small reminder on the DELETE request. It expects the id to be the parameter, not inside the body. The api request only returns a succesfull message or an 404 error. We can `void` it or expect the body object as generic. We'll let our try/catch handle the 404 for now. 

```TS
  async function deleteProduct(id: number) {
    if (loading.value) return

    loading.value = true
    error.value = null

    try {
      
      await request<void>(`/api/products/${id}`, {
        method: 'DELETE',
      })
      // We'll remove the local products later
      products.value = products.value.filter(p => p.id !== id)

    } catch (err) {
      error.value = err instanceof Error ? err.message : 'An unknown error occurred'
    } finally {
      loading.value = false
    }       
  }

```
Our ProductManagementPage already includes loading and error handling for the `initProducts` method. Perfect. That same code will work for the delete code as it comes from the same `ref<>` in the composable.


## Part 4: Role-Based UI

Right now, both admin and regular users see the same UI. But only admins can create and delete products; the backend rejects other users with 403. Let's hide the controls they can't use.

### Hide the form from non-admins

In `src/pages/ProductManagementPage.vue`, import `isAdmin` from `useAuth` and add a `v-if` to the `ProductForm`

```vue
<ProductForm v-if="isAdmin" .... />
```

### Hide delete from non-admins

In `src/components/ProductCard.vue`, add `v-if="isAdmin"` to the delete button so only admins see it.

### Test with both users

👉 **Exercise 3:** Test the full authorization flow:

1. Log in as `admin@example.com` — verify you see the form and delete buttons
2. Log out
3. Log in as `user@example.com` — verify the form is hidden and delete buttons are gone
4. As a regular user, verify you can still see the product list
5. Log out and back in as admin to confirm the controls reappear

👉 **Checkpoint:** UI adapts to the user's role.

---

## Part 5: Product Detail from Backend

**Problem:** If you navigate directly to `/products/3` by typing the URL, the detail page might show "Product not found" because the product list hasn't loaded yet.

**Solution:**
Adjust `getProduct` in our composable.
```ts
  async function getProduct(id: number) {
    if (loading.value) return

    loading.value = true
    error.value = null

    try {
      return await request<Product>(`/api/products/${id}`)

    } catch (err) {
      error.value = err instanceof Error ? err.message : 'An unknown error occurred'
      return undefined
    } finally {
      loading.value = false
    }

  }
```


### Update ProductDetailPage

👉 **Exercise 4:** Update `src/pages/ProductDetailPage.vue` to fetch the product by ID. Let's see if your Vue skills are still working!

1. Add refs for `product` (Product or null), `loading` (boolean), and `error` (string)
2. Call `getProduct` in `onMounted`, don't just await it in the script directly 
3. Update the template to show loading, error, and product states

The pattern is the same as your `fetchProducts` loading logic — try/catch with loading and error refs.

### Test it

1. Log in and navigate to a product detail page normally
2. Copy the URL (e.g., `/products/1`) and open it in a new tab
3. The product should load directly from the backend without needing the list first

👉 **Checkpoint:** Direct URL navigation works for product details.

---

👉 **Exercise 5:** Update the flow for updating a product to include the description and call PUT or PATCH on your API. 

👉 **Exercise 6:** Now all methods use the API in the composable. We don't need the localStorage products anymore. Remove it and remove the temporary calls to it we made earlier. 

## Protected routes

The `/products` page should only be accesibble if the user is logged-in. We can easily `v-if` the `RouterLink` in `App.vue`, but that doesn't keep users from directly entering the url in the adress bar of the browser. We need to protect the routes in our router. Still add that `v-if` to the `RouterLink` in `App.vue` to actually hide it, with the steps below we can prevent the direct access.

In the `/router/index.ts` file, add a meta parameter to the routes we need to protect, in which we state that authentication is required.
```TS
  { path: '/products', component: ProductManagementPage, meta: { requiresAuth: true } },
  { path: '/products/:id', component: ProductDetailPage, meta: { requiresAuth: true } },
```

Below the router export, we can still configure additional navigation behaviour. The `router.beforeEach` function acts as an interceptor that checks every navigation attempt before it is completed. The guard inspects the destination route using `to.matched.some` to determine if the `requiresAuth` flag is present in the route metadata. It then verifies the authentication status by accessing the `isLoggedIn` property from the `useAuth` composable. If the route is protected and `isLoggedIn` is false, the guard returns a redirect to the `/login` route, passing the original destination as a redirect query parameter. In all other cases, the guard simply allows the navigation to continue by returning nothing.

```TS
router.beforeEach((to, _from) => {
    const { isLoggedIn } = useAuth()
    const requiresAuth = to.matched.some(record => record.meta.requiresAuth)

    if (requiresAuth && !isLoggedIn.value) {
        return {
            path: '/login',
            query: { redirect: to.fullPath }
        }
    }
})
```

Sounds very similar to Express `middleware`? That's because the underlying concept is very similar! We're learning concepts that apply across many web frameworks, even if the terminology differs. 

And with that, we've reached the end of our lessons!

I hope you've learned a lot and enjoyed the process. More importantly, I hope you've gained an understanding of the underlying concepts, rather than just learning how to use one particular framework. These concepts and patterns are applicable across many frameworks and technologies, and will hopefully help you as you continue your journey as developers.

Good luck with everything you build next!
