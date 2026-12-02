import { Module } from '@nestjs/common';
import { GameEngineModule } from './game-engine/game-engine.module';

@Module({
  imports: [GameEngineModule],
  controllers: [],
  providers: [],
})
export class AppModule {}
