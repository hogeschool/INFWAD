import type { Category } from "./Category";
import type { Tag } from "./Tag";

export type Product = {
  id: number;
  name: string;
  price: number;
  category: Category;
  tags: Tag[];
};
