import { createParamDecorator, ExecutionContext } from '@nestjs/common';
import { Player } from '@database/entities';

export const CurrentUser = createParamDecorator(
  (data: unknown, ctx: ExecutionContext): Player => {
    const request = ctx.switchToHttp().getRequest();
    return request.user;
  },
);
